using MangaTranslator.Worker;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Hosting;

namespace MangaTranslator.IntegrationTests;

[Collection(DatabaseCollection.Name)]
public sealed class WorkerHostTests(DatabaseFixture database)
{
    [Fact]
    public async Task Worker_starts_and_reports_missing_models_without_failing()
    {
        var builder = Host.CreateApplicationBuilder(
            new HostApplicationBuilderSettings { DisableDefaults = true });
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:Database"] = database.ConnectionString,
            ["Models:RootPath"] = "folder-that-does-not-exist",
            ["Ollama:BaseUrl"] = "http://127.0.0.1:1",
            ["Ollama:ModelsByTargetLanguage:en"] = "model",
        });
        builder.Services.AddWorkerServices(builder.Configuration, AppContext.BaseDirectory);
        using var host = builder.Build();

        await host.StartAsync();
        var report = await host.Services.GetRequiredService<HealthCheckService>().CheckHealthAsync();
        await host.StopAsync();

        Assert.Equal(HealthStatus.Healthy, report.Entries["database"].Status);
        Assert.Equal(HealthStatus.Degraded, report.Entries["ollama"].Status);
        Assert.Equal(HealthStatus.Degraded, report.Entries["model-files"].Status);
    }

    [Fact]
    public void Api_and_worker_do_not_depend_on_each_other()
    {
        var api = typeof(Api.Health.HealthEndpoints).Assembly;
        var worker = typeof(WorkerServices).Assembly;

        Assert.DoesNotContain(api.GetReferencedAssemblies(), name => name.Name == worker.GetName().Name);
        Assert.DoesNotContain(worker.GetReferencedAssemblies(), name => name.Name == api.GetName().Name);
    }
}
