using MangaTranslator.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Testcontainers.PostgreSql;

namespace MangaTranslator.IntegrationTests;

/// <summary>
/// One temporary PostgreSQL container for the test run. Each test gets its own copy of a migrated database,
/// so tests can run in parallel. Testcontainers removes the container when the run ends.
/// </summary>
internal static class TestDatabase
{
    private const string TemplateName = "template_migrated";

    private static readonly Lazy<Task<PostgreSqlContainer>> Container = new(StartAsync);

    public static async Task<string> CreateAsync()
    {
        var container = await Container.Value;
        var name = $"test_{Guid.NewGuid():N}";
        await ExecuteAsync(container, $"CREATE DATABASE {name} TEMPLATE {TemplateName}");

        // Small pools keep many parallel tests below the server's connection limit.
        return ConnectionTo(container, name, pooling: true);
    }

    private static async Task<PostgreSqlContainer> StartAsync()
    {
        var container = new PostgreSqlBuilder("postgres:17-alpine").Build();
        await container.StartAsync();
        await ExecuteAsync(container, $"CREATE DATABASE {TemplateName}");

        // A database can only be copied while nobody is connected, so this connection is not pooled.
        await using var database = new MangaTranslatorDbContext(
            new DbContextOptionsBuilder<MangaTranslatorDbContext>()
                .UseNpgsql(ConnectionTo(container, TemplateName, pooling: false))
                .Options);
        await database.Database.MigrateAsync();
        return container;
    }

    private static async Task ExecuteAsync(PostgreSqlContainer container, string sql)
    {
        await using var connection = new NpgsqlConnection(ConnectionTo(container, "postgres", pooling: false));
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }

    private static string ConnectionTo(PostgreSqlContainer container, string database, bool pooling) =>
        new NpgsqlConnectionStringBuilder(container.GetConnectionString())
        {
            Database = database,
            Pooling = pooling,
            MaxPoolSize = 5,
            ConnectionIdleLifetime = 5,
            ConnectionPruningInterval = 2,
        }.ConnectionString;
}
