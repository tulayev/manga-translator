using System.Net;
using System.Net.Http.Json;
using MangaTranslator.Api.Health;

namespace MangaTranslator.IntegrationTests.Health;

[Collection(DatabaseCollection.Name)]
public sealed class HealthEndpointTests(DatabaseFixture database)
{
    private const string UnreachableDatabase =
        "Host=127.0.0.1;Port=1;Database=x;Username=x;Password=x;Timeout=2";

    [Fact]
    public async Task Live_answers_even_when_the_database_is_down()
    {
        await using var factory = new ApiFactory(UnreachableDatabase);
        using var client = factory.CreateClient();

        var health = await client.GetFromJsonAsync<HealthResponse>("/health/live");

        Assert.Equal("Healthy", health!.Status);
        Assert.Empty(health.Checks);
    }

    [Fact]
    public async Task Ready_reports_a_reachable_database()
    {
        await using var factory = new ApiFactory(database.ConnectionString);
        using var client = factory.CreateClient();

        var health = await client.GetFromJsonAsync<HealthResponse>("/health/ready");

        Assert.Equal("Healthy", health!.Checks.Single(check => check.Name == "database").Status);
    }

    [Fact]
    public async Task Ready_returns_service_unavailable_when_the_database_is_down()
    {
        await using var factory = new ApiFactory(UnreachableDatabase);
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/health/ready");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
    }
}
