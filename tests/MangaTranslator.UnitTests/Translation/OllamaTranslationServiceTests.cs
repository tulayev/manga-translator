using System.Net;
using System.Text.Json.Nodes;
using MangaTranslator.Application.Translation;
using MangaTranslator.Domain.Projects;
using MangaTranslator.Infrastructure.Configuration;
using MangaTranslator.Infrastructure.Translation;
using Microsoft.Extensions.Options;

namespace MangaTranslator.UnitTests.Translation;

public sealed class OllamaTranslationServiceTests
{
    private readonly FakeOllama _ollama = new();

    [Theory]
    [Trait("Requirement", "FR-004-01")]
    [Trait("Requirement", "FR-004-08")]
    [InlineData(Language.Russian, "russian-model")]
    [InlineData(Language.Uzbek, "uzbek-model")]
    public async Task Uses_the_model_set_for_the_target_language(Language target, string expectedModel)
    {
        var body = await SendAsync(target);

        Assert.Equal(expectedModel, body["model"]!.GetValue<string>());
        Assert.Contains($"English to {target}", body["messages"]!.ToJsonString().Replace(" (en)", string.Empty));
    }

    [Fact]
    [Trait("Requirement", "FR-004-10")]
    public async Task First_attempts_are_repeatable_and_retries_vary()
    {
        var first = (await SendAsync(Language.Russian))["options"]!.ToJsonString();
        var again = (await SendAsync(Language.Russian))["options"]!.ToJsonString();
        var retry = (await SendAsync(Language.Russian, attempt: 2))["options"]!;

        Assert.Equal(first, again);
        Assert.Equal(0, JsonNode.Parse(first)!["temperature"]!.GetValue<double>());
        Assert.NotEqual(0, retry["temperature"]!.GetValue<double>());
        Assert.Equal(2, retry["seed"]!.GetValue<int>());
    }

    [Fact]
    public async Task Reads_the_translation_from_a_structured_answer() =>
        Assert.Equal("salom", await Service().TranslateAsync(Request(Language.Uzbek), CancellationToken.None));

    [Fact]
    [Trait("Requirement", "FR-004-09")]
    public async Task Explains_that_a_model_is_missing()
    {
        _ollama.Status = HttpStatusCode.NotFound;

        var failure = await Assert.ThrowsAsync<TranslationUnavailableException>(() => SendAsync(Language.Russian));

        Assert.Contains("russian-model", failure.Message);
    }

    [Fact]
    [Trait("Requirement", "FR-004-09")]
    public async Task Explains_that_ollama_is_not_running()
    {
        _ollama.Failure = new HttpRequestException("refused");

        var failure = await Assert.ThrowsAsync<TranslationUnavailableException>(() => SendAsync(Language.Russian));

        Assert.Contains("Ollama", failure.Message);
    }

    [Fact]
    [Trait("Requirement", "FR-004-05")]
    public async Task An_aborted_endless_answer_counts_as_unusable_and_not_as_a_failure()
    {
        _ollama.Status = HttpStatusCode.InternalServerError;
        _ollama.Answer = """{"error":"prediction aborted, token repeat limit reached"}""";

        Assert.Empty(await Service().TranslateAsync(Request(Language.Uzbek), CancellationToken.None));
    }

    [Fact]
    [Trait("Requirement", "FR-004-09")]
    public async Task Passes_on_other_errors_of_the_server()
    {
        _ollama.Status = HttpStatusCode.InternalServerError;
        _ollama.Answer = """{"error":"out of memory"}""";

        var failure = await Assert.ThrowsAsync<TranslationUnavailableException>(() => SendAsync(Language.Russian));

        Assert.Contains("out of memory", failure.Message);
    }

    private static TranslationRequest Request(Language target, int attempt = 1) =>
        new("Hello!", Language.English, target, [], attempt);

    private async Task<JsonNode> SendAsync(Language target, int attempt = 1)
    {
        await Service().TranslateAsync(Request(target, attempt), CancellationToken.None);
        return JsonNode.Parse(_ollama.LastBody)!;
    }

    private OllamaTranslationService Service() => new(
        new HttpClient(_ollama, disposeHandler: false) { BaseAddress = new Uri("http://ollama.test") },
        Options.Create(new OllamaOptions
        {
            ModelsByTargetLanguage =
            {
                ["ru"] = new TranslationModelOptions { Name = "russian-model", PromptStyle = PromptStyle.TranslateGemma },
                ["uz"] = new TranslationModelOptions { Name = "uzbek-model" },
            },
        }));

    private sealed class FakeOllama : HttpMessageHandler
    {
        public HttpStatusCode Status { get; set; } = HttpStatusCode.OK;

        public Exception? Failure { get; set; }

        public string Answer { get; set; } = """{"message":{"content":"{\"translation\":\"salom\"}"}}""";

        public string LastBody { get; private set; } = string.Empty;

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            LastBody = await request.Content!.ReadAsStringAsync(cancellationToken);
            return Failure is null
                ? new HttpResponseMessage(Status)
                {
                    Content = new StringContent(Answer, null, "application/json"),
                }
                : throw Failure;
        }
    }
}
