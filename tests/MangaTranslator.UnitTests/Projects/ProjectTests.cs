using MangaTranslator.Domain.Projects;

namespace MangaTranslator.UnitTests.Projects;

[Trait("Requirement", "FR-002-09")]
public sealed class ProjectTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Completing_an_import_numbers_the_pages_and_forgets_the_upload()
    {
        var project = CreateProject();
        project.TryBeginImport(Now);

        project.CompleteImport([CreatePage(), CreatePage()], []);

        Assert.Equal(ProjectStatus.Ready, project.Status);
        Assert.Equal([1, 2], project.Pages.Select(page => page.Number));
        Assert.Empty(project.UploadedFiles);
        Assert.Null(project.ImportLeaseExpiresAt);
    }

    [Fact]
    [Trait("Requirement", "FR-002-13")]
    public void A_repeatedly_interrupted_import_fails()
    {
        var project = CreateProject();
        for (var attempt = 0; attempt < Project.MaxImportAttempts; attempt++)
        {
            Assert.True(project.TryBeginImport(Now));
        }

        Assert.False(project.TryBeginImport(Now));
        Assert.Equal(ProjectStatus.ImportFailed, project.Status);
        Assert.Equal(ImportFailureReason.InterruptedTooOften, project.FailureReason);
    }

    [Fact]
    public void A_finished_project_cannot_be_imported_again()
    {
        var project = CreateProject();
        project.FailImport(ImportFailureReason.DamagedFile);

        Assert.Throws<InvalidOperationException>(() => project.TryBeginImport(Now));
        Assert.Throws<InvalidOperationException>(() => project.CompleteImport([CreatePage()], []));
        Assert.Throws<InvalidOperationException>(() => project.FailImport(ImportFailureReason.Unexpected));
    }

    [Fact]
    public void A_project_without_pages_cannot_be_ready() =>
        Assert.Throws<InvalidOperationException>(() => CreateProject().CompleteImport([], []));

    [Fact]
    [Trait("Requirement", "FR-002-04")]
    public void Only_target_languages_are_accepted_as_target() =>
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new Project(Guid.NewGuid(), Guid.NewGuid(), "x", Language.Japanese, null, [], Now));

    private static Project CreateProject() => new(
        Guid.NewGuid(), Guid.NewGuid(), "Manga", Language.Russian, null,
        [new UploadedFile(0, "a.png", FileKind.Png, "key")], Now);

    private static Page CreatePage() => new(Guid.NewGuid(), "a.png", "key", FileKind.Png, 100, 100);
}
