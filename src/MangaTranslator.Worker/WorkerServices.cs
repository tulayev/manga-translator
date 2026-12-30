using MangaTranslator.Infrastructure;

namespace MangaTranslator.Worker;

public static class WorkerServices
{
    /// <summary>Registers everything the worker process needs. Business logic comes from the Application layer.</summary>
    public static IServiceCollection AddWorkerServices(
        this IServiceCollection services,
        IConfiguration configuration,
        string contentRootPath)
    {
        services.AddPersistence();
        services.AddLocalModels(configuration, contentRootPath);
        services.AddHostedService<DependencyReportService>();
        return services;
    }
}
