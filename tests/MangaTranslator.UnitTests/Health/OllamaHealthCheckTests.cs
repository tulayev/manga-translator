using System.Net;
using MangaTranslator.Infrastructure.Configuration;
using MangaTranslator.Infrastructure.Health;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;

namespace MangaTranslator.UnitTests.Health;

public sealed class OllamaHealthCheckTests
{
    [Fact]
    public async Task Reports_healthy_when_all_configured_models_are_installed()
    {
        var result = await CheckAsync(() => Json("""{"models":[{"name":"model-a:4b"},{"name":"model-b:4b"}]}"""));

        Assert.Equal(HealthStatus.Healthy, result.Status);
    }

    [Fact]
    public async Task Names_only_the_models_that_are_missing()
    {
        var result = await CheckAsync(() => Json("""{"models":[{"name":"model-a:4b"}]}"""));

        Assert.Equal(HealthStatus.Degraded, result.Status);
        Assert.Contains("model-b:4b", result.Description);
        Assert.DoesNotContain("model-a:4b", result.Description);
    }

    [Fact]
    public async Task Reports_degraded_when_the_server_is_unreachable() =>
        Assert.Equal(
            HealthStatus.Degraded,
            (await CheckAsync(() => throw new HttpRequestException("refused"))).Status);

    [Fact]
    public async Task Reports_degraded_when_the_server_times_out() =>
        Assert.Equal(
            HealthStatus.Degraded,
            (await CheckAsync(() => throw new TaskCanceledException("timeout"))).Status);

    private static TranslationModelOptions Model(string name) => new() { Name = name };

    private static HttpResponseMessage Json(string content) =>
        new(HttpStatusCode.OK) { Content = new StringContent(content, null, "application/json") };

    private static async Task<HealthCheckResult> CheckAsync(Func<HttpResponseMessage> respond)
    {
        using var client = new HttpClient(new StubHandler(respond)) { BaseAddress = new Uri("http://ollama.test") };
        var check = new OllamaHealthCheck(client, Options.Create(new OllamaOptions
        {
            BaseUrl = client.BaseAddress,
            ModelsByTargetLanguage = { ["en"] = Model("model-a:4b"), ["ru"] = Model("model-a:4b"), ["uz"] = Model("model-b:4b") },
        }));

        return await check.CheckHealthAsync(HealthCheckContexts.For(check));
    }

    private sealed class StubHandler(Func<HttpResponseMessage> respond) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken) => Task.FromResult(respond());
    }
}
