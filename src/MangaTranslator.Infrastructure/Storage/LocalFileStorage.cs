using System.ComponentModel.DataAnnotations;
using MangaTranslator.Application.Storage;
using Microsoft.Extensions.Options;

namespace MangaTranslator.Infrastructure.Storage;

public sealed class FileStorageOptions
{
    public const string SectionName = "Storage";

    /// <summary>Folder for uploads and pages. The API and the worker must use the same one.</summary>
    [Required]
    public string RootPath { get; set; } = string.Empty;
}

public sealed class LocalFileStorage(IOptions<FileStorageOptions> options) : IFileStorage
{
    private const int BufferSize = 81_920;

    // "Disk full" codes: ERROR_DISK_FULL and ERROR_HANDLE_DISK_FULL on Windows, ENOSPC on Linux.
    private static readonly int[] DiskFullCodes = [unchecked((int)0x80070070), unchecked((int)0x80070027), 28];

    private readonly string _root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(options.Value.RootPath));

    public async Task SaveAsync(string key, Stream content, CancellationToken cancellationToken)
    {
        var path = Resolve(key);

        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            await using var file = new FileStream(
                path, FileMode.CreateNew, FileAccess.Write, FileShare.None, BufferSize, useAsync: true);
            await content.CopyToAsync(file, cancellationToken);
        }
        catch (IOException exception) when (DiskFullCodes.Contains(exception.HResult))
        {
            throw new StorageFullException(exception);
        }
    }

    public Task<Stream> OpenReadAsync(string key, CancellationToken cancellationToken) =>
        Task.FromResult<Stream>(new FileStream(
            Resolve(key),
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read | FileShare.Delete,
            BufferSize,
            useAsync: true));

    public Task DeleteFolderAsync(string folder, CancellationToken cancellationToken)
    {
        var path = Resolve(folder);
        if (Directory.Exists(path))
        {
            Directory.Delete(path, recursive: true);
        }

        return Task.CompletedTask;
    }

    private string Resolve(string key)
    {
        var path = Path.GetFullPath(Path.Combine(_root, key));
        return path.StartsWith(_root + Path.DirectorySeparatorChar, StringComparison.Ordinal)
            ? path
            : throw new ArgumentException("The storage key points outside the storage folder.", nameof(key));
    }
}
