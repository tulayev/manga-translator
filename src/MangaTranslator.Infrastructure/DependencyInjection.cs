using MangaTranslator.Application.Accounts;
using MangaTranslator.Application.Imaging;
using MangaTranslator.Application.Imports;
using MangaTranslator.Application.Lettering;
using MangaTranslator.Application.Monitoring;
using MangaTranslator.Application.Pages;
using MangaTranslator.Application.Projects;
using MangaTranslator.Application.Reading;
using MangaTranslator.Application.Storage;
using MangaTranslator.Application.Translation;
using MangaTranslator.Infrastructure.Accounts;
using MangaTranslator.Infrastructure.Configuration;
using MangaTranslator.Infrastructure.Health;
using MangaTranslator.Infrastructure.Imaging;
using MangaTranslator.Infrastructure.Imports;
using MangaTranslator.Infrastructure.Lettering;
using MangaTranslator.Infrastructure.Monitoring;
using MangaTranslator.Infrastructure.Persistence;
using MangaTranslator.Infrastructure.Reading;
using MangaTranslator.Infrastructure.Storage;
using MangaTranslator.Infrastructure.Translation;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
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

        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<IProjectRepository, ProjectRepository>();
        services.AddScoped<IImportQueue, ImportQueue>();
        services.AddScoped<IPendingDeletionQueue, PendingDeletionQueue>();
        services.AddScoped<IWorkerHeartbeatStore, WorkerHeartbeatStore>();

        services.AddHealthChecks()
            .AddDbContextCheck<MangaTranslatorDbContext>("database", HealthStatus.Unhealthy, [ReadinessTag]);

        return services;
    }

    /// <summary>Registers file storage and upload limits. Used by the API and the worker.</summary>
    public static IServiceCollection AddProjectStorage(
        this IServiceCollection services,
        IConfiguration configuration,
        string contentRootPath)
    {
        services.AddOptions<FileStorageOptions>()
            .Bind(configuration.GetSection(FileStorageOptions.SectionName))
            .PostConfigure(options => options.RootPath = string.IsNullOrWhiteSpace(options.RootPath)
                ? string.Empty
                : Path.GetFullPath(options.RootPath, contentRootPath))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddSingleton<IFileStorage, LocalFileStorage>();
        services.AddOptions<UploadLimits>().Bind(configuration.GetSection(UploadLimits.SectionName));
        services.AddSingleton(provider => provider.GetRequiredService<IOptions<UploadLimits>>().Value);
        return services;
    }

    /// <summary>Registers user accounts. Used only by the API.</summary>
    /// <returns>The Identity builder, so that the host can add its sign-in handling.</returns>
    public static IdentityBuilder AddAccounts(this IServiceCollection services)
    {
        services.AddScoped<IAccountService, AccountService>();
        return services
            .AddIdentityCore<ApplicationUser>(options =>
            {
                options.User.RequireUniqueEmail = true;

                // Any valid email may be a user name. The address itself is checked by AccountService.
                options.User.AllowedUserNameCharacters = string.Empty;
                options.Password.RequiredLength = AccountService.MinPasswordLength;
                options.Password.RequireDigit = false;
                options.Password.RequireLowercase = false;
                options.Password.RequireUppercase = false;
                options.Password.RequireNonAlphanumeric = false;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
            })
            .AddEntityFrameworkStores<MangaTranslatorDbContext>();
    }

    /// <summary>Registers the use cases for uploading and viewing projects. Used only by the API.</summary>
    public static IServiceCollection AddProjectUploads(this IServiceCollection services)
    {
        services.AddScoped<CreateProjectHandler>();
        services.AddHealthChecks()
            .AddCheck<WorkerHealthCheck>("worker", HealthStatus.Degraded, [ReadinessTag]);
        return services;
    }

    /// <summary>Registers the import use case with its file readers. Used only by the worker.</summary>
    public static IServiceCollection AddProjectImports(this IServiceCollection services)
    {
        services.AddSingleton<IUploadReader, ImageUploadReader>();
        services.AddSingleton<IUploadReader, ArchiveUploadReader>();
        services.AddSingleton<IUploadReader, PdfUploadReader>();
        services.AddSingleton<IImageInspector, SkiaImageInspector>();
        services.AddScoped<ImportNextProjectHandler>();
        services.AddScoped<StorageCleanup>();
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

    /// <summary>Registers everything needed to translate a page. Requires <see cref="AddLocalModels"/>.</summary>
    public static IServiceCollection AddPageTranslation(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<ReadingLimits>().Bind(configuration.GetSection(ReadingLimits.SectionName));
        services.AddSingleton(provider => provider.GetRequiredService<IOptions<ReadingLimits>>().Value);
        services.AddOptions<LetteringLimits>().Bind(configuration.GetSection(LetteringLimits.SectionName));
        services.AddSingleton(provider => provider.GetRequiredService<IOptions<LetteringLimits>>().Value);

        // Models and fonts take long to load, so there is one instance of each.
        services.AddSingleton<IPageImageCodec, SkiaPageImageCodec>();
        services.AddSingleton<ITextRegionDetector, ComicTextRegionDetector>();
        services.AddSingleton<GeneralTextReader>();
        services.AddSingleton<JapaneseTextReader>();
        services.AddSingleton<IOcrService, LocalOcrService>();
        services.AddSingleton<IImageCleanupService, OpenCvImageCleanupService>();
        services.AddSingleton<ITranslatedTextRenderer, SkiaTranslatedTextRenderer>();
        services.AddHttpClient<ITranslationService, OllamaTranslationService>((provider, client) =>
        {
            var options = provider.GetRequiredService<IOptions<OllamaOptions>>().Value;
            client.BaseAddress = options.BaseUrl;
            client.Timeout = options.Timeout;
        });

        services.AddScoped<PageReader>();
        services.AddScoped<BlockTranslator>();
        services.AddScoped<PageLetterer>();
        services.AddScoped<TranslatePageHandler>();
        return services;
    }
}
