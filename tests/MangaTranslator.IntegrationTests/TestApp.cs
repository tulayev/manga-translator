using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using MangaTranslator.Api.Auth;
using MangaTranslator.Api.Projects;
using MangaTranslator.Worker;
using Microsoft.AspNetCore.Mvc.Testing.Handlers;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;

namespace MangaTranslator.IntegrationTests;

/// <summary>The API and the worker together, with their own database, storage folder and clock.</summary>
internal sealed class TestApp : IAsyncDisposable
{
    public const string Password = "correct horse battery";

    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    private readonly DirectoryInfo _root;
    private readonly ApiFactory _factory;
    private readonly ServiceProvider _worker;

    private TestApp(string connectionString, IReadOnlyDictionary<string, string>? settings)
    {
        _root = Directory.CreateTempSubdirectory("manga-translator-tests-");
        _factory = new ApiFactory(connectionString, _root.FullName, Clock, Logs, settings);

        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:Database"] = connectionString,
            ["Storage:RootPath"] = FilesFolder,
            ["Models:RootPath"] = "missing",
            ["Ollama:BaseUrl"] = "http://127.0.0.1:1",
            ["Ollama:ModelsByTargetLanguage:en:Name"] = "model",
        }).Build();
        _worker = new ServiceCollection()
            .AddSingleton<IConfiguration>(configuration)
            .AddSingleton<TimeProvider>(Clock)
            .AddLogging()
            .AddWorkerServices(configuration, _root.FullName)
            .BuildServiceProvider();
    }

    public FakeTimeProvider Clock { get; } = new(DateTimeOffset.UtcNow);

    public CollectedLogs Logs { get; } = new();

    public string FilesFolder => Path.Combine(_root.FullName, "files");

    public IServiceProvider WorkerServices => _worker;

    public ApiFactory Api => _factory;

    public static async Task<TestApp> StartAsync(IReadOnlyDictionary<string, string>? settings = null) =>
        new(await TestDatabase.CreateAsync(), settings);

    /// <summary>A browser with its own cookies, sending antiforgery tokens as Angular does.</summary>
    public async Task<HttpClient> OpenBrowserAsync()
    {
        var cookies = new CookieContainer();
        var browser = _factory.CreateDefaultClient(
            new AntiforgeryHandler(cookies), new CookieContainerHandler(cookies));
        (await browser.GetAsync("/api/auth/antiforgery")).EnsureSuccessStatusCode();
        return browser;
    }

    public async Task<HttpClient> LogInNewUserAsync(string? email = null)
    {
        var browser = await OpenBrowserAsync();
        var response = await browser.PostAsJsonAsync(
            "/api/auth/register", new CredentialsRequest(email ?? $"{Guid.NewGuid():N}@example.com", Password));
        response.EnsureSuccessStatusCode();
        return browser;
    }

    /// <summary>Handles all waiting work, as the worker's loop does.</summary>
    public async Task RunWorkerAsync()
    {
        var work = ActivatorUtilities.CreateInstance<ProjectWorkService>(_worker);
        while (await work.RunOnceAsync(CancellationToken.None))
        {
        }
    }

    public IReadOnlyList<string> StoredFiles() => Directory.Exists(FilesFolder)
        ? Directory.GetFiles(FilesFolder, "*", SearchOption.AllDirectories)
        : [];

    public async ValueTask DisposeAsync()
    {
        await _worker.DisposeAsync();
        await _factory.DisposeAsync();
        _root.Delete(recursive: true);
    }

    private sealed class AntiforgeryHandler(CookieContainer cookies) : DelegatingHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var token = cookies.GetCookies(request.RequestUri!)[AntiforgeryProtection.ReadableCookieName]?.Value;
            if (request.Method != HttpMethod.Get && token is not null)
            {
                request.Headers.Add(AntiforgeryProtection.HeaderName, token);
            }

            return base.SendAsync(request, cancellationToken);
        }
    }
}

internal sealed class CollectedLogs : ILoggerProvider
{
    private readonly ConcurrentQueue<string> _messages = new();

    public IEnumerable<string> Messages => _messages;

    public ILogger CreateLogger(string categoryName) => new Logger(_messages);

    public void Dispose()
    {
    }

    private sealed class Logger(ConcurrentQueue<string> messages) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter) =>
            messages.Enqueue($"{formatter(state, exception)} {exception}");
    }
}

internal static class BrowserExtensions
{
    public static Task<HttpResponseMessage> UploadAsync(
        this HttpClient browser,
        (string Name, byte[] Content)[] files,
        string? targetLanguage = "ru",
        string? sourceLanguage = null,
        string? name = null)
    {
        var form = new MultipartFormDataContent();
        AddField(form, "targetLanguage", targetLanguage);
        AddField(form, "sourceLanguage", sourceLanguage);
        AddField(form, "name", name);
        foreach (var (fileName, content) in files)
        {
            var part = new ByteArrayContent(content);
            part.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
            form.Add(part, "files", fileName);
        }

        return browser.PostAsync("/api/projects", form);
    }

    public static async Task<Guid> CreateProjectAsync(
        this HttpClient browser, params (string Name, byte[] Content)[] files)
    {
        var response = await browser.UploadAsync(files);
        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<CreatedProjectResponse>())!.Id;
    }

    public static async Task<ProjectResponse> GetProjectAsync(this HttpClient browser, Guid projectId) =>
        (await browser.GetFromJsonAsync<ProjectResponse>($"/api/projects/{projectId}", TestApp.Json))!;

    private static void AddField(MultipartFormDataContent form, string name, string? value)
    {
        if (value is not null)
        {
            form.Add(new StringContent(value), name);
        }
    }
}
