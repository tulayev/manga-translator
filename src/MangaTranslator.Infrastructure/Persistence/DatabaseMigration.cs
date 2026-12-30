using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.DependencyInjection;

namespace MangaTranslator.Infrastructure.Persistence;

public static class DatabaseMigration
{
    /// <summary>Applies pending migrations. Safe when both hosts start together, because EF Core takes a lock.</summary>
    public static async Task MigrateDatabaseAsync(
        this IServiceProvider services, CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<MangaTranslatorDbContext>()
            .Database.MigrateAsync(cancellationToken);
    }
}

/// <summary>Lets the EF Core tools create migrations without a running database or configured host.</summary>
internal sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<MangaTranslatorDbContext>
{
    public MangaTranslatorDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<MangaTranslatorDbContext>().UseNpgsql("Host=design-time").Options);
}
