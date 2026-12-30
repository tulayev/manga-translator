using System.Text.Json;
using MangaTranslator.Infrastructure.Configuration;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;

namespace MangaTranslator.Infrastructure.Health;

/// <summary>
/// Checks that every model file is present with the expected size.
/// Checksums are verified at download time; hashing several hundred megabytes on each probe would be wasteful.
/// </summary>
public sealed class ModelFilesHealthCheck(IOptions<ModelFileOptions> options) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        var rootPath = options.Value.RootPath;
        ModelManifest manifest;

        try
        {
            manifest = await ModelManifest.LoadAsync(rootPath, cancellationToken);
        }
        catch (Exception exception) when (exception is IOException or JsonException or UnauthorizedAccessException)
        {
            return new HealthCheckResult(
                context.Registration.FailureStatus, "The model manifest could not be read.", exception);
        }

        var invalidFiles = manifest.Files
            .Where(file => !IsPresent(rootPath, file))
            .Select(file => file.Path)
            .ToList();

        return invalidFiles.Count == 0
            ? HealthCheckResult.Healthy("All model files are present.")
            : new HealthCheckResult(
                context.Registration.FailureStatus,
                $"Missing or incomplete model files: {string.Join(", ", invalidFiles)}. Run scripts/setup-models.ps1.");
    }

    private static bool IsPresent(string rootPath, ModelManifestFile file)
    {
        var info = new FileInfo(Path.Combine(rootPath, file.Path));
        return info.Exists && info.Length == file.Size;
    }
}
