using MangaTranslator.Application.Monitoring;
using MangaTranslator.Worker;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace MangaTranslator.IntegrationTests;

public sealed class WorkerHostTests
{
    [Fact]
    [Trait("Requirement", "FR-002-22")]
    public async Task Worker_starts_without_models_and_records_what_is_missing()
    {
        var folder = Directory.CreateTempSubdirectory("manga-translator-tests-");
        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings { DisableDefaults = true });
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:Database"] = await TestDatabase.CreateAsync(),
            ["Storage:RootPath"] = folder.FullName,
            ["Models:RootPath"] = "folder-that-does-not-exist",
            ["Ollama:BaseUrl"] = "http://127.0.0.1:1",
            ["Ollama:ModelsByTargetLanguage:en:Name"] = "model",
        });
        builder.Services.AddWorkerServices(builder.Configuration, folder.FullName);
        using var host = builder.Build();

        await host.StartAsync();
        var heartbeat = await WaitForHeartbeatAsync(host.Services);
        await host.StopAsync();
        folder.Delete(recursive: true);

        Assert.True(heartbeat.Dependencies.Single(dependency => dependency.Name == "database").IsHealthy);
        Assert.False(heartbeat.Dependencies.Single(dependency => dependency.Name == "ollama").IsHealthy);
        Assert.False(heartbeat.Dependencies.Single(dependency => dependency.Name == "model-files").IsHealthy);
    }

    [Fact]
    public void Api_and_worker_do_not_depend_on_each_other()
    {
        var api = typeof(Api.Health.HealthEndpoints).Assembly;
        var worker = typeof(WorkerServices).Assembly;

        Assert.DoesNotContain(api.GetReferencedAssemblies(), name => name.Name == worker.GetName().Name);
        Assert.DoesNotContain(worker.GetReferencedAssemblies(), name => name.Name == api.GetName().Name);
    }

    private static async Task<WorkerHeartbeat> WaitForHeartbeatAsync(IServiceProvider services)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        while (true)
        {
            await using var scope = services.CreateAsyncScope();
            var heartbeats = scope.ServiceProvider.GetRequiredService<IWorkerHeartbeatStore>();
            if (await heartbeats.GetLatestAsync(timeout.Token) is { } heartbeat)
            {
                return heartbeat;
            }

            await Task.Delay(100, timeout.Token);
        }
    }
}
