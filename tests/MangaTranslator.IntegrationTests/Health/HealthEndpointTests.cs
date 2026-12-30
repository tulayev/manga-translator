using System.Net;
using System.Net.Http.Json;
using MangaTranslator.Api.Health;
using MangaTranslator.Application.Monitoring;
using MangaTranslator.Tests.Shared;
using Microsoft.Extensions.DependencyInjection;

namespace MangaTranslator.IntegrationTests.Health;

public sealed class HealthEndpointTests
{
    private const string UnreachableDatabase =
        "Host=127.0.0.1;Port=1;Database=x;Username=x;Password=x;Timeout=2";

    [Fact]
    public async Task Only_readiness_depends_on_the_database()
    {
        var folder = Directory.CreateTempSubdirectory("manga-translator-tests-");
        await using (var factory = new ApiFactory(UnreachableDatabase, folder.FullName))
        {
            using var client = factory.CreateClient();

            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/health/live")).StatusCode);
            Assert.Equal(HttpStatusCode.ServiceUnavailable, (await client.GetAsync("/health/ready")).StatusCode);
        }

        folder.Delete(recursive: true);
    }

    [Fact]
    [Trait("Requirement", "FR-002-22")]
    public async Task Reports_a_stopped_worker_and_keeps_uploads_until_it_runs()
    {
        await using var app = await TestApp.StartAsync();
        using var browser = await app.LogInNewUserAsync();

        var projectId = await browser.CreateProjectAsync(("page.png", TestFiles.Png()));
        var (statusCode, stopped) = await GetWorkerStateAsync(browser);

        Assert.Equal(HttpStatusCode.OK, statusCode);
        Assert.Equal("Degraded", stopped.Status);
        Assert.Contains("not running", stopped.Description);
        Assert.Equal(Domain.Projects.ProjectStatus.Importing, (await browser.GetProjectAsync(projectId)).Status);

        await RecordHeartbeatAsync(app, new DependencyState("database", true, null));
        await app.RunWorkerAsync();

        Assert.Equal("Healthy", (await GetWorkerStateAsync(browser)).Worker.Status);
        Assert.Equal(Domain.Projects.ProjectStatus.Ready, (await browser.GetProjectAsync(projectId)).Status);

        app.Clock.Advance(TimeSpan.FromSeconds(61));
        Assert.Contains("not running", (await GetWorkerStateAsync(browser)).Worker.Description);
    }

    [Fact]
    [Trait("Requirement", "FR-002-22")]
    public async Task Names_what_the_worker_is_missing()
    {
        await using var app = await TestApp.StartAsync();
        using var client = app.Api.CreateClient();

        await RecordHeartbeatAsync(app, new DependencyState("ollama", false, "Ollama is not reachable."));

        var (_, worker) = await GetWorkerStateAsync(client);
        Assert.Equal("Degraded", worker.Status);
        Assert.Contains("Ollama is not reachable.", worker.Description);
    }

    private static async Task RecordHeartbeatAsync(TestApp app, DependencyState dependency)
    {
        await using var scope = app.WorkerServices.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IWorkerHeartbeatStore>().RecordAsync(
            new WorkerHeartbeat(app.Clock.GetUtcNow(), [dependency]), CancellationToken.None);
    }

    private static async Task<(HttpStatusCode StatusCode, HealthCheckResponse Worker)> GetWorkerStateAsync(
        HttpClient client)
    {
        var response = await client.GetAsync("/health/ready");
        var health = await response.Content.ReadFromJsonAsync<HealthResponse>();
        return (response.StatusCode, health!.Checks.Single(check => check.Name == "worker"));
    }
}
