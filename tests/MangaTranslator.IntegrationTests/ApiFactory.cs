using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

namespace MangaTranslator.IntegrationTests;

/// <summary>Runs the API in memory with the given database, folders and clock.</summary>
public sealed class ApiFactory(
    string connectionString,
    string storageRoot,
    TimeProvider? clock = null,
    ILoggerProvider? logs = null,
    IReadOnlyDictionary<string, string>? settings = null) : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Database", connectionString);
        builder.UseSetting("Storage:RootPath", Path.Combine(storageRoot, "files"));
        builder.UseSetting("DataProtection:KeysPath", Path.Combine(storageRoot, "keys"));
        foreach (var (key, value) in settings ?? new Dictionary<string, string>())
        {
            builder.UseSetting(key, value);
        }

        builder.ConfigureTestServices(services =>
        {
            if (clock is not null)
            {
                services.RemoveAll<TimeProvider>();
                services.AddSingleton(clock);
            }

            if (logs is not null)
            {
                services.AddSingleton(logs);
            }
        });
    }
}
