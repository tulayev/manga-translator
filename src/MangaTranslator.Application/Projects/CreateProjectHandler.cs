using MangaTranslator.Application.Common;
using MangaTranslator.Application.Storage;
using MangaTranslator.Domain.Projects;

namespace MangaTranslator.Application.Projects;

public sealed record IncomingFile(string FileName, string? MediaType, long Length, Func<Stream> OpenRead);

public sealed record CreateProjectCommand(
    Guid OwnerId,
    string? Name,
    string? TargetLanguage,
    string? SourceLanguage,
    IReadOnlyList<IncomingFile> Files);

/// <summary>Checks an upload, stores its files and creates a project that waits to be imported.</summary>
public sealed class CreateProjectHandler(
    IProjectRepository projects,
    IFileStorage storage,
    IPendingDeletionQueue pendingDeletions,
    UploadLimits limits,
    TimeProvider timeProvider)
{
    public const int MaxNameLength = 200;
    public const string AutomaticSourceLanguage = "auto";

    // Long enough to store any allowed upload before an abandoned one is removed.
    private static readonly TimeSpan AbandonedUploadAge = TimeSpan.FromHours(1);

    public async Task<Guid> HandleAsync(CreateProjectCommand command, CancellationToken cancellationToken)
    {
        var targetLanguage = ParseTargetLanguage(command.TargetLanguage);
        var sourceLanguage = ParseSourceLanguage(command.SourceLanguage);
        CheckSizes(command.Files);
        var kinds = await RecogniseAsync(command.Files, cancellationToken);
        CheckCombination(kinds);

        var projectId = Guid.NewGuid();
        var name = ChooseName(command);

        // Planned first, so that files of an upload that never becomes a project are removed later.
        await pendingDeletions.AddAsync(
            StorageKeys.ProjectFolder(projectId),
            timeProvider.GetUtcNow() + AbandonedUploadAge,
            cancellationToken);

        var uploadedFiles = await StoreAsync(projectId, command.Files, kinds, cancellationToken);
        var project = new Project(
            projectId, command.OwnerId, name, targetLanguage, sourceLanguage, uploadedFiles, timeProvider.GetUtcNow());
        await projects.AddAsync(project, cancellationToken);
        return projectId;
    }

    private static Language ParseTargetLanguage(string? code) =>
        Languages.FromCode(code) is { } language && Languages.IsTarget(language)
            ? language
            : throw Invalid("Choose English (en), Russian (ru) or Uzbek (uz).", "targetLanguage");

    private static Language? ParseSourceLanguage(string? code)
    {
        if (string.IsNullOrWhiteSpace(code) || code.Equals(AutomaticSourceLanguage, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        return Languages.FromCode(code) ?? throw Invalid("This source language is not supported.", "sourceLanguage");
    }

    private static string ChooseName(CreateProjectCommand command)
    {
        var name = FileNames.ForDisplay(command.Name);
        if (name.Length > MaxNameLength)
        {
            throw Invalid($"The name can have at most {MaxNameLength} characters.", "name");
        }

        if (name.Length > 0)
        {
            return name;
        }

        var fileName = FileNames.WithoutFolder(FileNames.ForDisplay(command.Files[0].FileName));
        var baseName = Path.GetFileNameWithoutExtension(fileName).Trim();
        return baseName.Length switch
        {
            0 => "Untitled",
            > MaxNameLength => baseName[..MaxNameLength],
            _ => baseName,
        };
    }

    private void CheckSizes(IReadOnlyList<IncomingFile> files)
    {
        if (files.Count == 0)
        {
            throw Invalid("Choose at least one file.", "files");
        }

        if (files.Count > limits.MaxPages)
        {
            throw new RequestFailedException(
                FailureKind.TooLarge, $"A project can have at most {limits.MaxPages} pages.", "files");
        }

        if (files.Sum(file => file.Length) > limits.MaxUploadBytes)
        {
            throw TooLarge("The upload", limits.MaxUploadBytes);
        }

        if (files.FirstOrDefault(file => file.Length == 0) is { } emptyFile)
        {
            throw Invalid($"\"{FileNames.ForDisplay(emptyFile.FileName)}\" is empty.", "files");
        }
    }

    private async Task<IReadOnlyList<FileKind>> RecogniseAsync(
        IReadOnlyList<IncomingFile> files,
        CancellationToken cancellationToken)
    {
        var kinds = new List<FileKind>(files.Count);

        foreach (var file in files)
        {
            var name = FileNames.ForDisplay(file.FileName);
            if (!FileKinds.TryFromName(file.FileName, out var expected))
            {
                throw Unsupported($"\"{name}\" is not supported. Use PNG, JPEG, WebP, ZIP, CBZ, RAR, CBR or PDF.");
            }

            await using var content = file.OpenRead();
            var start = new byte[FileKinds.SignatureLength];
            var length = await content.ReadAtLeastAsync(
                start, start.Length, throwOnEndOfStream: false, cancellationToken);
            var actual = FileKinds.FromContent(start.AsSpan(0, length));

            if (actual != expected || !FileKinds.AgreesWithDeclaredType(expected.Value, file.MediaType))
            {
                var expectedName = FileKinds.IsImage(expected.Value) ? "image" : expected.Value.ToString().ToUpperInvariant();
                throw Unsupported($"\"{name}\" is not a valid {expectedName} file, or its extension does not match its content.");
            }

            if (FileKinds.IsImage(expected.Value) && file.Length > limits.MaxImageBytes)
            {
                throw TooLarge($"The image \"{name}\"", limits.MaxImageBytes);
            }

            kinds.Add(expected.Value);
        }

        return kinds;
    }

    private static void CheckCombination(IReadOnlyList<FileKind> kinds)
    {
        if (kinds.Count > 1 && !kinds.All(FileKinds.IsImage))
        {
            throw Invalid("Upload either images, or one archive, or one PDF.", "files");
        }
    }

    private async Task<IReadOnlyList<UploadedFile>> StoreAsync(
        Guid projectId,
        IReadOnlyList<IncomingFile> files,
        IReadOnlyList<FileKind> kinds,
        CancellationToken cancellationToken)
    {
        var uploadedFiles = new List<UploadedFile>(files.Count);

        for (var index = 0; index < files.Count; index++)
        {
            var key = StorageKeys.NewUpload(projectId);
            await using var content = files[index].OpenRead();
            await storage.SaveAsync(key, content, cancellationToken);
            uploadedFiles.Add(new UploadedFile(
                index, FileNames.ForDisplay(files[index].FileName), kinds[index], key));
        }

        return uploadedFiles;
    }

    private static RequestFailedException Invalid(string message, string field) =>
        new(FailureKind.Invalid, message, field);

    private static RequestFailedException Unsupported(string message) =>
        new(FailureKind.UnsupportedType, message, "files");

    private static RequestFailedException TooLarge(string subject, long maxBytes) =>
        new(FailureKind.TooLarge, $"{subject} is larger than {maxBytes / (1024 * 1024)} MB.", "files");
}
