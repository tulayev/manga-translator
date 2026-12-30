using MangaTranslator.Application.Imports;
using MangaTranslator.Application.Storage;
using MangaTranslator.Domain.Projects;
using MangaTranslator.Tests.Shared;
using Microsoft.Extensions.DependencyInjection;

namespace MangaTranslator.IntegrationTests.Projects;

public sealed class ProjectImportTests
{
    [Fact]
    [Trait("Requirement", "FR-002-10")]
    public async Task Unusable_files_are_listed_and_the_rest_is_imported()
    {
        await using var app = await TestApp.StartAsync();
        using var browser = await app.LogInNewUserAsync();

        var projectId = await browser.CreateProjectAsync(("manga.zip", TestFiles.Zip(
            ("1.png", TestFiles.Png()),
            ("2.png", TestFiles.DamagedPng()),
            ("3.webp", TestFiles.WebP()),
            ("notes.txt", "text"u8.ToArray()))));
        await app.RunWorkerAsync();

        var project = await browser.GetProjectAsync(projectId);
        Assert.Equal(ProjectStatus.Ready, project.Status);
        Assert.Equal(["1.png", "3.webp"], project.Pages.Select(page => page.OriginalName));
        Assert.Equal(
            [("2.png", SkipReason.DamagedImage), ("notes.txt", SkipReason.NotAnImage)],
            project.SkippedFiles.Select(file => (file.OriginalName, file.Reason)).Order());
        Assert.All(project.SkippedFiles, file => Assert.NotEmpty(file.Message));
    }

    [Fact]
    [Trait("Requirement", "FR-002-11")]
    [Trait("Requirement", "FR-002-12")]
    public async Task Failed_imports_explain_themselves_and_leave_nothing_behind()
    {
        await using var app = await TestApp.StartAsync();
        using var browser = await app.LogInNewUserAsync();

        var textOnly = await browser.CreateProjectAsync(("a.zip", TestFiles.Zip(("a.txt", [1]))));
        var encrypted = await browser.CreateProjectAsync(("b.zip", TestFiles.EncryptedZip()));
        await app.RunWorkerAsync();
        await app.RunWorkerAsync();

        await AssertFailedAsync(textOnly, ImportFailureReason.NoUsablePages);
        await AssertFailedAsync(encrypted, ImportFailureReason.PasswordProtected);
        Assert.Empty(app.StoredFiles());

        async Task AssertFailedAsync(Guid projectId, ImportFailureReason reason)
        {
            var project = await browser.GetProjectAsync(projectId);
            Assert.Equal(ProjectStatus.ImportFailed, project.Status);
            Assert.Equal(reason, project.Failure!.Reason);
            Assert.Empty(project.Pages);
        }
    }

    [Fact]
    [Trait("Requirement", "FR-002-08")]
    public async Task An_archive_that_unpacks_too_far_names_the_limit()
    {
        await using var app = await TestApp.StartAsync();
        using var browser = await app.LogInNewUserAsync();

        var projectId = await browser.CreateProjectAsync(("a.zip", TestFiles.Zip(("a.png", new byte[5_000_000]))));
        await app.RunWorkerAsync();

        var failure = (await browser.GetProjectAsync(projectId)).Failure!;
        Assert.Equal(ImportFailureReason.UnpackedSizeTooLarge, failure.Reason);
        Assert.Contains("100 times", failure.Message);
    }

    [Fact]
    [Trait("Requirement", "FR-002-13")]
    public async Task An_interrupted_import_restarts_without_duplicates()
    {
        await using var app = await TestApp.StartAsync();
        using var browser = await app.LogInNewUserAsync();
        var projectId = await browser.CreateProjectAsync(("a.png", TestFiles.Png()));

        // A worker that claimed the project, stored one page and then crashed.
        await using (var crashed = app.WorkerServices.CreateAsyncScope())
        {
            await crashed.ServiceProvider.GetRequiredService<IImportQueue>().ClaimNextAsync(
                app.Clock.GetUtcNow(), TimeSpan.FromMinutes(2), CancellationToken.None);
            await crashed.ServiceProvider.GetRequiredService<IFileStorage>().SaveAsync(
                StorageKeys.Page(projectId, 1, Guid.NewGuid()), new MemoryStream([1]), CancellationToken.None);
        }

        await app.RunWorkerAsync();
        Assert.Equal(ProjectStatus.Importing, (await browser.GetProjectAsync(projectId)).Status);

        app.Clock.Advance(TimeSpan.FromMinutes(3));
        await app.RunWorkerAsync();
        await app.RunWorkerAsync();

        var project = await browser.GetProjectAsync(projectId);
        Assert.Equal(ProjectStatus.Ready, project.Status);
        Assert.Single(project.Pages);
        Assert.Single(app.StoredFiles());
    }

    [Fact]
    [Trait("Requirement", "FR-002-13")]
    public async Task Two_workers_never_claim_the_same_project()
    {
        await using var app = await TestApp.StartAsync();
        using var browser = await app.LogInNewUserAsync();
        await browser.CreateProjectAsync(("a.png", TestFiles.Png()));

        var claims = await Task.WhenAll(ClaimAsync(), ClaimAsync(), ClaimAsync());

        Assert.Single(claims, project => project is not null);

        async Task<Project?> ClaimAsync()
        {
            await using var scope = app.WorkerServices.CreateAsyncScope();
            return await scope.ServiceProvider.GetRequiredService<IImportQueue>().ClaimNextAsync(
                app.Clock.GetUtcNow(), TimeSpan.FromMinutes(2), CancellationToken.None);
        }
    }

    [Fact]
    [Trait("Requirement", "FR-002-12")]
    public async Task Files_of_an_upload_that_never_became_a_project_are_removed()
    {
        await using var app = await TestApp.StartAsync();
        await using (var scope = app.Api.Services.CreateAsyncScope())
        {
            var folder = StorageKeys.ProjectFolder(Guid.NewGuid());
            await scope.ServiceProvider.GetRequiredService<IPendingDeletionQueue>().AddAsync(
                folder, app.Clock.GetUtcNow().AddHours(1), CancellationToken.None);
            await scope.ServiceProvider.GetRequiredService<IFileStorage>().SaveAsync(
                $"{folder}/uploads/a", new MemoryStream([1]), CancellationToken.None);
        }

        await app.RunWorkerAsync();
        Assert.Single(app.StoredFiles());

        app.Clock.Advance(TimeSpan.FromHours(2));
        await app.RunWorkerAsync();
        Assert.Empty(app.StoredFiles());
    }

    [Fact]
    [Trait("Requirement", "FR-002-15")]
    public async Task Entry_names_never_decide_where_files_are_written()
    {
        await using var app = await TestApp.StartAsync();
        using var browser = await app.LogInNewUserAsync();

        await browser.CreateProjectAsync(("a.zip", TestFiles.Zip(("../../evil.png", TestFiles.Png()))));
        await app.RunWorkerAsync();

        var parent = Directory.GetParent(app.FilesFolder)!.FullName;
        Assert.DoesNotContain(
            Directory.GetFiles(parent, "*", SearchOption.AllDirectories), path => path.Contains("evil"));
    }
}
