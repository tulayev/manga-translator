using System.Net.Http.Json;
using System.Text.Json;
using MangaTranslator.Infrastructure.Configuration;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;

namespace MangaTranslator.Infrastructure.Health;

/// <summary>Checks that Ollama answers and has every configured translation model.</summary>
public sealed class OllamaHealthCheck(HttpClient httpClient, IOptions<OllamaOptions> options) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        HashSet<string> installedModels;

        try
        {
            var response = await httpClient.GetFromJsonAsync<TagsResponse>("api/tags", cancellationToken);
            installedModels = (response?.Models ?? [])
                .Select(model => model.Name)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
        }
        catch (Exception exception) when (
            exception is HttpRequestException or JsonException
            || (exception is OperationCanceledException && !cancellationToken.IsCancellationRequested))
        {
            return new HealthCheckResult(
                context.Registration.FailureStatus, "Ollama is not reachable. Start it and try again.", exception);
        }

        var missingModels = options.Value.ModelsByTargetLanguage.Values
            .Select(model => model.Name)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Where(model => !installedModels.Contains(model))
            .ToList();

        return missingModels.Count == 0
            ? HealthCheckResult.Healthy("Ollama is running with all configured models.")
            : new HealthCheckResult(
                context.Registration.FailureStatus,
                $"Missing Ollama models: {string.Join(", ", missingModels)}. Run scripts/setup-models.ps1.");
    }

    private sealed record TagsResponse(IReadOnlyList<InstalledModel>? Models);

    private sealed record InstalledModel(string Name);
}
