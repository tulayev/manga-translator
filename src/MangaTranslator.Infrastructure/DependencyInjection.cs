using MangaTranslator.Infrastructure.Configuration;
using MangaTranslator.Infrastructure.Health;
using MangaTranslator.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;

namespace MangaTranslator.Infrastructure;

public static class DependencyInjection
{
    public const string ConnectionStringName = "Database";
    public const string ReadinessTag = "ready";

    private static readonly TimeSpan OllamaProbeTimeout = TimeSpan.FromSeconds(3);

    /// <summary>Registers the database and its health check. Used by the API and the worker.</summary>
    public static IServiceCollection AddPersistence(this IServiceCollection services)
    {
        services.AddDbContext<MangaTranslatorDbContext>((provider, options) =>
        {
            // Resolved lazily so that test hosts can override the configuration.
            var connectionString = provider.GetRequiredService<IConfiguration>()
                .GetConnectionString(ConnectionStringName)
                ?? throw new InvalidOperationException(
                    $"Connection string '{ConnectionStringName}' is missing. Run scripts/setup-dev.ps1.");
            options.UseNpgsql(connectionString);
        });

        services.AddHealthChecks()
            .AddDbContextCheck<MangaTranslatorDbContext>("database", HealthStatus.Unhealthy, [ReadinessTag]);

        return services;
    }

    /// <summary>Registers the local AI models and their health checks. Used only by the worker.</summary>
    public static IServiceCollection AddLocalModels(
        this IServiceCollection services,
        IConfiguration configuration,
        string contentRootPath)
    {
        services.AddOptions<ModelFileOptions>()
            .Bind(configuration.GetSection(ModelFileOptions.SectionName))
            .PostConfigure(options => options.RootPath = string.IsNullOrWhiteSpace(options.RootPath)
                ? string.Empty
                : Path.GetFullPath(options.RootPath, contentRootPath))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<OllamaOptions>()
            .Bind(configuration.GetSection(OllamaOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddHttpClient<OllamaHealthCheck>((provider, client) =>
        {
            client.BaseAddress = provider.GetRequiredService<IOptions<OllamaOptions>>().Value.BaseUrl;
            client.Timeout = OllamaProbeTimeout;
        });

        services.AddHealthChecks()
            .AddCheck<OllamaHealthCheck>("ollama", HealthStatus.Degraded, [ReadinessTag])
            .AddCheck<ModelFilesHealthCheck>("model-files", HealthStatus.Degraded, [ReadinessTag]);

        return services;
    }
}
