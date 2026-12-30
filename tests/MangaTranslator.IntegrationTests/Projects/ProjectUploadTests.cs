using System.Net;
using System.Net.Http.Json;
using MangaTranslator.Domain.Projects;
using MangaTranslator.Tests.Shared;
using Microsoft.AspNetCore.Mvc;

namespace MangaTranslator.IntegrationTests.Projects;

public sealed class ProjectUploadTests
{
    [Fact]
    [Trait("Requirement", "FR-002-01")]
    [Trait("Requirement", "FR-002-06")]
    [Trait("Requirement", "FR-002-19")]
    public async Task Images_keep_their_order_and_name_the_project()
    {
        await using var app = await TestApp.StartAsync();
        using var browser = await app.LogInNewUserAsync();

        var projectId = await browser.CreateProjectAsync(("b.png", TestFiles.Png()), ("a.jpg", TestFiles.Jpeg()));
        await app.RunWorkerAsync();

        var project = await browser.GetProjectAsync(projectId);
        Assert.Equal("b", project.Name);
        Assert.Equal(["b.png", "a.jpg"], project.Pages.Select(page => page.OriginalName));
        Assert.Equal([1, 2], project.Pages.Select(page => page.Number));
    }

    [Theory]
    [InlineData("manga.cbz")]
    [InlineData("manga.cbr")]
    [Trait("Requirement", "FR-002-02")]
    [Trait("Requirement", "FR-002-06")]
    public async Task Archive_pages_are_in_natural_order(string fileName)
    {
        await using var app = await TestApp.StartAsync();
        using var browser = await app.LogInNewUserAsync();
        (string, byte[])[] entries =
            [("page10.png", TestFiles.Png()), ("page2.png", TestFiles.Png()), ("page1.png", TestFiles.Png())];

        var projectId = await browser.CreateProjectAsync(
            (fileName, fileName.EndsWith("cbz") ? TestFiles.Zip(entries) : TestFiles.Rar(entries)));
        await app.RunWorkerAsync();

        var project = await browser.GetProjectAsync(projectId);
        Assert.Equal(["page1.png", "page2.png", "page10.png"], project.Pages.Select(page => page.OriginalName));
        Assert.Equal(3, app.StoredFiles().Count);
    }

    [Fact]
    [Trait("Requirement", "FR-002-03")]
    [Trait("Requirement", "FR-002-09")]
    [Trait("Requirement", "FR-002-14")]
    public async Task A_pdf_is_accepted_first_and_converted_later()
    {
        await using var app = await TestApp.StartAsync();
        using var browser = await app.LogInNewUserAsync();

        var projectId = await browser.CreateProjectAsync(("volume.pdf", TestFiles.Pdf(3)));
        Assert.Equal(ProjectStatus.Importing, (await browser.GetProjectAsync(projectId)).Status);
        await app.RunWorkerAsync();

        var project = await browser.GetProjectAsync(projectId);
        Assert.Equal(ProjectStatus.Ready, project.Status);
        Assert.Equal(3, project.Pages.Count);
        var image = await browser.GetAsync(project.Pages[0].SourceImageUrl);
        Assert.Equal("image/png", image.Content.Headers.ContentType!.MediaType);
    }

    [Theory]
    [InlineData("ja", null, "targetLanguage")]
    [InlineData("de", null, "targetLanguage")]
    [InlineData(null, null, "targetLanguage")]
    [InlineData("ru", "de", "sourceLanguage")]
    [Trait("Requirement", "FR-002-04")]
    [Trait("Requirement", "FR-002-05")]
    public async Task Unsupported_languages_are_refused(string? target, string? source, string field)
    {
        await using var app = await TestApp.StartAsync();
        using var browser = await app.LogInNewUserAsync();

        var response = await browser.UploadAsync([("a.png", TestFiles.Png())], target, source);

        await AssertProblemAsync(response, HttpStatusCode.BadRequest, field, "language|English");
        Assert.Empty(app.StoredFiles());
    }

    [Theory]
    [InlineData("en", null, "auto")]
    [InlineData("ru", "auto", "auto")]
    [InlineData("uz", "ja", "ja")]
    [Trait("Requirement", "FR-002-04")]
    [Trait("Requirement", "FR-002-05")]
    public async Task Chosen_languages_are_recorded(string target, string? source, string expectedSource)
    {
        await using var app = await TestApp.StartAsync();
        using var browser = await app.LogInNewUserAsync();

        await browser.UploadAsync([("a.png", TestFiles.Png())], target, source);

        var projects = await browser.GetFromJsonAsync<Api.Projects.ProjectListResponse>("/api/projects", TestApp.Json);
        var project = Assert.Single(projects!.Items);
        Assert.Equal((target, expectedSource), (project.TargetLanguage, project.SourceLanguage));
    }

    [Fact]
    [Trait("Requirement", "FR-002-07")]
    public async Task Files_that_are_not_what_they_claim_are_refused()
    {
        await using var app = await TestApp.StartAsync();
        using var browser = await app.LogInNewUserAsync();

        var fakeImage = await browser.UploadAsync([("page.png", "just text"u8.ToArray())]);
        var wrongType = await browser.UploadAsync([("page.jpg", TestFiles.Png())]);
        var unknown = await browser.UploadAsync([("page.exe", TestFiles.Png())]);

        await AssertProblemAsync(fakeImage, HttpStatusCode.UnsupportedMediaType, "files", "not a valid image");
        await AssertProblemAsync(wrongType, HttpStatusCode.UnsupportedMediaType, "files", "not a valid image");
        await AssertProblemAsync(unknown, HttpStatusCode.UnsupportedMediaType, "files", "not supported");
        Assert.Empty(app.StoredFiles());
    }

    [Fact]
    public async Task Empty_and_mixed_uploads_are_refused()
    {
        await using var app = await TestApp.StartAsync();
        using var browser = await app.LogInNewUserAsync();

        var nothing = await browser.UploadAsync([]);
        var emptyFile = await browser.UploadAsync([("a.png", [])]);
        var mixed = await browser.UploadAsync([("a.png", TestFiles.Png()), ("b.pdf", TestFiles.Pdf(1))]);

        await AssertProblemAsync(nothing, HttpStatusCode.BadRequest, "files", "at least one");
        await AssertProblemAsync(emptyFile, HttpStatusCode.BadRequest, "files", "empty");
        await AssertProblemAsync(mixed, HttpStatusCode.BadRequest, "files", "either images");
    }

    [Fact]
    [Trait("Requirement", "FR-002-08")]
    public async Task Uploads_over_a_limit_are_refused()
    {
        await using var app = await TestApp.StartAsync(new Dictionary<string, string>
        {
            ["UploadLimits:MaxUploadBytes"] = "2097152",
            ["UploadLimits:MaxImageBytes"] = "1048576",
            ["UploadLimits:MaxPages"] = "3",
        });
        using var browser = await app.LogInNewUserAsync();
        byte[] large = [.. TestFiles.Png(), .. new byte[1_200_000]];
        var small = TestFiles.Png();

        var image = await browser.UploadAsync([("a.png", large)]);
        var upload = await browser.UploadAsync([("a.png", large), ("b.png", large)]);
        var onePart = await browser.UploadAsync([("a.zip", new byte[2_500_000])]);
        var pages = await browser.UploadAsync([("1.png", small), ("2.png", small), ("3.png", small), ("4.png", small)]);

        await AssertProblemAsync(image, HttpStatusCode.RequestEntityTooLarge, "files", "larger than 1 MB");
        await AssertProblemAsync(upload, HttpStatusCode.RequestEntityTooLarge, "files", "larger than 2 MB");
        await AssertProblemAsync(onePart, HttpStatusCode.RequestEntityTooLarge, "files", "larger than 2 MB");
        await AssertProblemAsync(pages, HttpStatusCode.RequestEntityTooLarge, "files", "at most 3 pages");
    }

    [Fact]
    [Trait("Requirement", "FR-002-20")]
    public async Task The_eleventh_upload_in_a_minute_is_refused()
    {
        await using var app = await TestApp.StartAsync();
        using var browser = await app.LogInNewUserAsync();
        using var other = await app.LogInNewUserAsync();
        for (var upload = 0; upload < 10; upload++)
        {
            await browser.CreateProjectAsync(("a.png", TestFiles.Png()));
        }

        var refused = await browser.UploadAsync([("a.png", TestFiles.Png())]);

        Assert.Equal(HttpStatusCode.TooManyRequests, refused.StatusCode);
        await other.CreateProjectAsync(("a.png", TestFiles.Png()));
    }

    private static async Task AssertProblemAsync(
        HttpResponseMessage response, HttpStatusCode statusCode, string field, string expectedText)
    {
        Assert.Equal(statusCode, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.Matches(expectedText, Assert.Single(problem!.Errors[field]));
    }
}
