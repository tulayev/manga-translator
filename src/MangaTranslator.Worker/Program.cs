using MangaTranslator.Infrastructure.Persistence;
using MangaTranslator.Worker;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddWorkerServices(builder.Configuration, builder.Environment.ContentRootPath);

var host = builder.Build();
if (host.Services.GetRequiredService<IHostEnvironment>().IsDevelopment())
{
    await host.Services.MigrateDatabaseAsync();
}

await host.RunAsync();
