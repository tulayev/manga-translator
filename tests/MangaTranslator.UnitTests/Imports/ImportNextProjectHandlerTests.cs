using MangaTranslator.Application.Imports;
using MangaTranslator.Application.Projects;
using MangaTranslator.Application.Storage;
using MangaTranslator.Domain.Projects;
using MangaTranslator.Tests.Shared;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

namespace MangaTranslator.UnitTests.Imports;

public sealed class ImportNextProjectHandlerTests
{
    private readonly FakeQueue _queue = new();
    private readonly FakeStorage _storage = new();
    private readonly FakeReader _reader = new();
    private readonly FakeTimeProvider _clock = new();
    private readonly UploadLimits _limits = new() { MaxPages = 3 };

    [Fact]
    public async Task Does_nothing_when_no_project_is_waiting()
    {
        _queue.Project = null;

        Assert.False(await HandleAsync());
    }

    [Fact]
    [Trait("Requirement", "FR-002-10")]
    public async Task Reports_unusable_files_and_keeps_the_rest()
    {
        _reader.Pages =
        [
            new("2.png", new MemoryStream(TestFiles.Png())),
            new("1.png", new MemoryStream(TestFiles.Png())),
            new("wrong.jpg", new MemoryStream(TestFiles.Png())),
            new("text.png", new MemoryStream("text"u8.ToArray())),
            CandidatePage.Skipped("notes.txt", SkipReason.NotAnImage),
        ];

        await HandleAsync();

        Assert.Equal(ProjectStatus.Ready, _queue.Finished!.Status);
        Assert.Equal(["1.png", "2.png"], _queue.Finished.Pages.Select(page => page.OriginalName));
        Assert.Equal(
            [SkipReason.TypeMismatch, SkipReason.DamagedImage, SkipReason.NotAnImage],
            _queue.Finished.SkippedFiles.Select(file => file.Reason));
        Assert.EndsWith("/uploads", _queue.ObsoleteFolder);
    }

    [Fact]
    [Trait("Requirement", "FR-002-08")]
    public async Task Fails_when_there_are_too_many_pages()
    {
        _reader.Pages = [.. Enumerable.Range(1, 4).Select(
            number => new CandidatePage($"{number}.png", new MemoryStream(TestFiles.Png())))];

        await HandleAsync();

        AssertFailed(ImportFailureReason.TooManyPages);
    }

    [Fact]
    [Trait("Requirement", "FR-002-11")]
    [Trait("Requirement", "FR-002-12")]
    public async Task Fails_and_discards_all_files_when_no_page_is_usable()
    {
        _reader.Pages = [CandidatePage.Skipped("notes.txt", SkipReason.NotAnImage)];

        await HandleAsync();

        AssertFailed(ImportFailureReason.NoUsablePages);
        Assert.Single(_queue.Finished!.SkippedFiles);
    }

    [Fact]
    [Trait("Requirement", "FR-002-12")]
    public async Task Fails_with_a_clear_reason_when_storage_is_full()
    {
        _reader.Pages = [new("1.png", new MemoryStream(TestFiles.Png()))];
        _storage.SaveFailure = new StorageFullException(new IOException());

        await HandleAsync();

        AssertFailed(ImportFailureReason.StorageFull);
    }

    [Fact]
    [Trait("Requirement", "NFR-12")]
    public async Task Gives_an_unexpected_failure_a_reference()
    {
        _reader.Pages = [new("1.png", new MemoryStream(TestFiles.Png()))];
        _storage.SaveFailure = new InvalidOperationException("internal detail");

        await HandleAsync();

        AssertFailed(ImportFailureReason.Unexpected);
        Assert.NotNull(_queue.Finished!.FailureReference);
    }

    [Fact]
    [Trait("Requirement", "FR-002-13")]
    public async Task Gives_the_project_back_when_the_worker_shuts_down()
    {
        using var shutdown = new CancellationTokenSource();
        _reader.Pages = [new("1.png", new MemoryStream(TestFiles.Png()))];
        _reader.BeforeEachPage = shutdown.Cancel;

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => HandleAsync(shutdown.Token));

        Assert.True(_queue.WasReleased);
        Assert.Null(_queue.Finished);
    }

    [Fact]
    public async Task Stops_without_saving_when_the_project_was_deleted()
    {
        _queue.IsClaimValid = false;
        _reader.Pages = [new("1.png", new MemoryStream(TestFiles.Png()))];
        _reader.BeforeEachPage = () => _clock.Advance(TimeSpan.FromMinutes(1));

        Assert.True(await HandleAsync());

        Assert.Null(_queue.Finished);
        Assert.Empty(_storage.SavedKeys);
    }

    private void AssertFailed(ImportFailureReason reason)
    {
        Assert.Equal(ProjectStatus.ImportFailed, _queue.Finished!.Status);
        Assert.Equal(reason, _queue.Finished.FailureReason);
        Assert.Empty(_queue.Finished.Pages);
        Assert.Equal(StorageKeys.ProjectFolder(_queue.Finished.Id), _queue.ObsoleteFolder);
    }

    private Task<bool> HandleAsync(CancellationToken cancellationToken = default) =>
        new ImportNextProjectHandler(
            _queue,
            [_reader],
            new FakeInspector(),
            _storage,
            _limits,
            _clock,
            NullLogger<ImportNextProjectHandler>.Instance).HandleAsync(cancellationToken);

    private sealed class FakeQueue : IImportQueue
    {
        public Project? Project { get; set; } = new(
            Guid.NewGuid(), Guid.NewGuid(), "Manga", Language.English, null,
            [new UploadedFile(0, "manga.cbz", FileKind.Zip, "upload")], DateTimeOffset.UnixEpoch);

        public bool IsClaimValid { get; set; } = true;

        public Project? Finished { get; private set; }

        public string? ObsoleteFolder { get; private set; }

        public bool WasReleased { get; private set; }

        public Task<Project?> ClaimNextAsync(DateTimeOffset now, TimeSpan lease, CancellationToken cancellationToken)
        {
            Project?.TryBeginImport(now + lease);
            return Task.FromResult(Project);
        }

        public Task<bool> RenewAsync(
            Guid projectId, int importAttempt, DateTimeOffset leaseExpiresAt, CancellationToken cancellationToken) =>
            Task.FromResult(IsClaimValid);

        public Task ReleaseAsync(Guid projectId, int importAttempt, CancellationToken cancellationToken)
        {
            WasReleased = true;
            return Task.CompletedTask;
        }

        public Task<bool> FinishAsync(Project project, string obsoleteFolder, CancellationToken cancellationToken)
        {
            Finished = project;
            ObsoleteFolder = obsoleteFolder;
            return Task.FromResult(true);
        }
    }

    private sealed class FakeReader : IUploadReader
    {
        public IReadOnlyList<CandidatePage> Pages { get; set; } = [];

        public Action BeforeEachPage { get; set; } = () => { };

        public bool OrdersPagesByName => true;

        public bool CanRead(FileKind kind) => true;

        public async IAsyncEnumerable<CandidatePage> ReadAsync(
            UploadedFile file,
            Stream content,
            [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken)
        {
            await Task.CompletedTask;
            foreach (var page in Pages)
            {
                BeforeEachPage();
                cancellationToken.ThrowIfCancellationRequested();
                yield return page;
            }
        }
    }

    private sealed class FakeStorage : IFileStorage
    {
        public Exception? SaveFailure { get; set; }

        public List<string> SavedKeys { get; } = [];

        public Task SaveAsync(string key, Stream content, CancellationToken cancellationToken)
        {
            SavedKeys.Add(key);
            return SaveFailure is null ? Task.CompletedTask : Task.FromException(SaveFailure);
        }

        public Task<Stream> OpenReadAsync(string key, CancellationToken cancellationToken) =>
            Task.FromResult<Stream>(new MemoryStream());

        public Task DeleteFolderAsync(string folder, CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class FakeInspector : IImageInspector
    {
        public ImageInspection Inspect(ReadOnlyMemory<byte> image) => new(null, 100, 100);
    }
}
