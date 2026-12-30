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
        services.AddProjectStorage(configuration, contentRootPath);
        services.AddProjectImports();
        services.AddLocalModels(configuration, contentRootPath);
        services.AddHostedService<HeartbeatService>();
        services.AddHostedService<ProjectWorkService>();
        return services;
    }
}
