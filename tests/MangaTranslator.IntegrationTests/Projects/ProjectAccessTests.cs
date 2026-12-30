using System.Net;
using System.Net.Http.Json;
using MangaTranslator.Api.Projects;
using MangaTranslator.Tests.Shared;

namespace MangaTranslator.IntegrationTests.Projects;

public sealed class ProjectAccessTests
{
    [Fact]
    [Trait("Requirement", "FR-002-14")]
    [Trait("Requirement", "FR-002-16")]
    public async Task A_page_image_is_returned_byte_for_byte()
    {
        await using var app = await TestApp.StartAsync();
        using var browser = await app.LogInNewUserAsync();
        var original = TestFiles.RotatedJpeg(120, 160);
        var projectId = await browser.CreateProjectAsync(("a.jpg", original));
        await app.RunWorkerAsync();

        var page = (await browser.GetProjectAsync(projectId)).Pages.Single();
        var response = await browser.GetAsync(page.SourceImageUrl);

        Assert.Equal(original, await response.Content.ReadAsByteArrayAsync());
        Assert.Equal("image/jpeg", response.Content.Headers.ContentType!.MediaType);
        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.True(response.Headers.CacheControl!.Private);
    }

    [Fact]
    [Trait("Requirement", "FR-002-16")]
    public async Task Projects_are_listed_newest_first_in_pages()
    {
        await using var app = await TestApp.StartAsync();
        using var browser = await app.LogInNewUserAsync();
        foreach (var name in (string[])["first", "second", "third"])
        {
            await browser.UploadAsync([("a.png", TestFiles.Png())], name: name);
            app.Clock.Advance(TimeSpan.FromSeconds(1));
        }

        var firstPage = await ListAsync("?page=1&pageSize=2");
        var secondPage = await ListAsync("?page=2&pageSize=2");

        Assert.Equal(["third", "second"], firstPage.Items.Select(project => project.Name));
        Assert.Equal(["first"], secondPage.Items.Select(project => project.Name));
        Assert.Equal(3, secondPage.TotalCount);
        Assert.Equal(HttpStatusCode.BadRequest, (await browser.GetAsync("/api/projects?pageSize=1000")).StatusCode);

        async Task<ProjectListResponse> ListAsync(string query) =>
            (await browser.GetFromJsonAsync<ProjectListResponse>($"/api/projects{query}", TestApp.Json))!;
    }

    [Fact]
    [Trait("Requirement", "FR-002-18")]
    [Trait("Requirement", "NFR-06")]
    public async Task Another_users_project_does_not_seem_to_exist()
    {
        await using var app = await TestApp.StartAsync();
        using var owner = await app.LogInNewUserAsync();
        using var stranger = await app.LogInNewUserAsync();
        var projectId = await owner.CreateProjectAsync(("a.png", TestFiles.Png()));
        await app.RunWorkerAsync();
        var image = (await owner.GetProjectAsync(projectId)).Pages.Single().SourceImageUrl;

        var list = await stranger.GetFromJsonAsync<ProjectListResponse>("/api/projects", TestApp.Json);

        Assert.Empty(list!.Items);
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.GetAsync($"/api/projects/{projectId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.GetAsync(image)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.DeleteAsync($"/api/projects/{projectId}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await owner.GetAsync(image)).StatusCode);
    }

    [Fact]
    [Trait("Requirement", "FR-002-17")]
    public async Task Deleting_a_project_removes_its_files()
    {
        await using var app = await TestApp.StartAsync();
        using var browser = await app.LogInNewUserAsync();
        var imported = await browser.CreateProjectAsync(("a.png", TestFiles.Png()));
        await app.RunWorkerAsync();
        var waiting = await browser.CreateProjectAsync(("b.png", TestFiles.Png()));

        Assert.Equal(HttpStatusCode.NoContent, (await browser.DeleteAsync($"/api/projects/{imported}")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await browser.DeleteAsync($"/api/projects/{waiting}")).StatusCode);
        await app.RunWorkerAsync();

        Assert.Equal(HttpStatusCode.NotFound, (await browser.GetAsync($"/api/projects/{imported}")).StatusCode);
        Assert.Empty(app.StoredFiles());
    }
}
