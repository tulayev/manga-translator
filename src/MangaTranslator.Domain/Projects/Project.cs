namespace MangaTranslator.Domain.Projects;

/// <summary>One upload by one user: a single page or a whole manga.</summary>
public sealed class Project
{
    /// <summary>A file that keeps crashing the worker must not block the queue forever.</summary>
    public const int MaxImportAttempts = 3;

    private readonly List<UploadedFile> _uploadedFiles = [];
    private readonly List<Page> _pages = [];
    private readonly List<SkippedFile> _skippedFiles = [];

    private Project()
    {
    }

    public Project(
        Guid id,
        Guid ownerId,
        string name,
        Language targetLanguage,
        Language? sourceLanguage,
        IEnumerable<UploadedFile> uploadedFiles,
        DateTimeOffset createdAt)
    {
        if (!Languages.IsTarget(targetLanguage))
        {
            throw new ArgumentOutOfRangeException(nameof(targetLanguage), targetLanguage, "Not a target language.");
        }

        Id = id;
        OwnerId = ownerId;
        Name = name;
        TargetLanguage = targetLanguage;
        SourceLanguage = sourceLanguage;
        CreatedAt = createdAt;
        _uploadedFiles.AddRange(uploadedFiles);
    }

    public Guid Id { get; private set; }

    public Guid OwnerId { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public Language TargetLanguage { get; private set; }

    /// <summary>The language chosen by the user, or <c>null</c> to detect it.</summary>
    public Language? SourceLanguage { get; private set; }

    public ProjectStatus Status { get; private set; } = ProjectStatus.Importing;

    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>Counts started imports. It also identifies the current one, so that an outdated worker cannot save.</summary>
    public int ImportAttempt { get; private set; }

    /// <summary>Until this moment the import belongs to one worker.</summary>
    public DateTimeOffset? ImportLeaseExpiresAt { get; private set; }

    public ImportFailureReason? FailureReason { get; private set; }

    /// <summary>Identifies an unexpected failure in the logs.</summary>
    public string? FailureReference { get; private set; }

    public IReadOnlyList<UploadedFile> UploadedFiles => _uploadedFiles;

    public IReadOnlyList<Page> Pages => _pages;

    public IReadOnlyList<SkippedFile> SkippedFiles => _skippedFiles;

    /// <summary>Starts an import attempt. Returns <c>false</c> when too many attempts were interrupted.</summary>
    public bool TryBeginImport(DateTimeOffset leaseExpiresAt)
    {
        EnsureImporting();

        if (ImportAttempt >= MaxImportAttempts)
        {
            FailImport(ImportFailureReason.InterruptedTooOften);
            return false;
        }

        ImportAttempt++;
        ImportLeaseExpiresAt = leaseExpiresAt;
        return true;
    }

    public void CompleteImport(IEnumerable<Page> pages, IEnumerable<SkippedFile> skippedFiles)
    {
        EnsureImporting();

        _pages.AddRange(pages);
        if (_pages.Count == 0)
        {
            throw new InvalidOperationException("A project cannot be ready without pages.");
        }

        for (var index = 0; index < _pages.Count; index++)
        {
            _pages[index].Number = index + 1;
        }

        _skippedFiles.AddRange(skippedFiles);
        Finish(ProjectStatus.Ready);
    }

    public void FailImport(
        ImportFailureReason reason,
        string? reference = null,
        IEnumerable<SkippedFile>? skippedFiles = null)
    {
        EnsureImporting();

        FailureReason = reason;
        FailureReference = reference;
        _skippedFiles.AddRange(skippedFiles ?? []);
        Finish(ProjectStatus.ImportFailed);
    }

    private void Finish(ProjectStatus status)
    {
        Status = status;
        ImportLeaseExpiresAt = null;
        _uploadedFiles.Clear();
    }

    private void EnsureImporting()
    {
        if (Status != ProjectStatus.Importing)
        {
            throw new InvalidOperationException($"The project is {Status}, not {ProjectStatus.Importing}.");
        }
    }
}
