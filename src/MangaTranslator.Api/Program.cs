using System.Text.Json;
using System.Text.Json.Serialization;
using MangaTranslator.Api;
using MangaTranslator.Api.Auth;
using MangaTranslator.Api.Errors;
using MangaTranslator.Api.Health;
using MangaTranslator.Api.Projects;
using MangaTranslator.Infrastructure;
using MangaTranslator.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<RequestFailedExceptionHandler>();
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase)));
builder.Services.AddPersistence();
builder.Services.AddProjectStorage(builder.Configuration, builder.Environment.ContentRootPath);
builder.Services.AddProjectUploads();
builder.Services.AddApiRateLimits();
builder.AddApiAuthentication();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    await app.Services.MigrateDatabaseAsync();
}

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
app.UseApiAntiforgery();
app.MapHealthEndpoints();
app.MapAuthEndpoints();
app.MapProjectEndpoints();

app.Run();
