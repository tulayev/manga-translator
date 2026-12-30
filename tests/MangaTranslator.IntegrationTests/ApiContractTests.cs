using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using YamlDotNet.Serialization;

namespace MangaTranslator.IntegrationTests;

public sealed partial class ApiContractTests
{
    private static readonly string[] Methods = ["get", "post", "put", "patch", "delete"];

    [Fact]
    public async Task The_documented_endpoints_are_exactly_the_running_ones()
    {
        await using var app = await TestApp.StartAsync();

        var running = app.Api.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>()
            .SelectMany(endpoint => (endpoint.Metadata.GetMetadata<HttpMethodMetadata>()?.HttpMethods ?? ["GET"])
                .Select(method => $"{method.ToLowerInvariant()} {Normalise(endpoint.RoutePattern.RawText!)}"));

        Assert.Equal(ReadDocumented().Order(), running.Order());
    }

    private static IEnumerable<string> ReadDocumented()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(folder.FullName, "MangaTranslator.slnx")))
        {
            folder = folder.Parent!;
        }

        var yaml = File.ReadAllText(Path.Combine(folder.FullName, "docs", "api", "openapi.yaml"));
        var document = new DeserializerBuilder().Build().Deserialize<Dictionary<string, object>>(yaml);
        return from path in (Dictionary<object, object>)document["paths"]
               from method in ((Dictionary<object, object>)path.Value).Keys.Cast<string>()
               where Methods.Contains(method)
               select $"{method} {path.Key}";
    }

    private static string Normalise(string route) => "/" + RouteConstraint().Replace(route, "}").Trim('/');

    [GeneratedRegex(@":\w+\}")]
    private static partial Regex RouteConstraint();
}
