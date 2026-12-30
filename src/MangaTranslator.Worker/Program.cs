using MangaTranslator.Worker;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddWorkerServices(builder.Configuration, builder.Environment.ContentRootPath);

await builder.Build().RunAsync();
