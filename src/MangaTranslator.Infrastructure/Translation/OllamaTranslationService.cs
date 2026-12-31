using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using MangaTranslator.Application.Translation;
using MangaTranslator.Domain.Projects;
using MangaTranslator.Infrastructure.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace MangaTranslator.Infrastructure.Translation;

/// <summary>Translates with a model that runs in Ollama on this computer.</summary>
public sealed class OllamaTranslationService(
    HttpClient httpClient, IOptions<OllamaOptions> options, ILogger<OllamaTranslationService> logger)
    : ITranslationService
{
    private const int MaxAnswerTokens = 400;
    private const double RetryTemperature = 0.4;
    private const int MaxStarts = 3;

    /// <summary>Part of the error Ollama reports when it stops a model that repeats itself endlessly.</summary>
    private const string EndlessAnswerError = "token repeat limit";

    /// <summary>Part of the error Ollama reports when the program that runs the model has crashed.</summary>
    private const string CrashedModelError = "process has terminated";

    public async Task<string> TranslateAsync(TranslationRequest request, CancellationToken cancellationToken)
    {
        var code = request.Target.ToCode();
        var model = options.Value.ModelsByTargetLanguage.GetValueOrDefault(code)
            ?? throw new TranslationUnavailableException($"No translation model is configured for '{code}'.");

        var body = CreateBody(request, model);
        try
        {
            using var response = await SendAsync(body, model.Name, cancellationToken);
            if (response.StatusCode is HttpStatusCode.NotFound)
            {
                throw new TranslationUnavailableException(
                    $"The translation model {model.Name} is not installed. Run scripts/setup-models.ps1.");
            }

            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync(cancellationToken);
                if (error.Contains(EndlessAnswerError, StringComparison.Ordinal))
                {
                    return string.Empty; // Only this answer is unusable. The model itself works.
                }

                throw new TranslationUnavailableException($"Ollama reported an error for {model.Name}: {error}");
            }

            var answer = await response.Content.ReadFromJsonAsync<ChatResponse>(cancellationToken);
            var content = answer?.Message?.Content ?? string.Empty;
            return model.PromptStyle is PromptStyle.General ? ReadTranslation(content) : content;
        }
        catch (HttpRequestException exception)
        {
            throw new TranslationUnavailableException("Ollama is not reachable. Start it and try again.", exception);
        }
        catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            throw new TranslationUnavailableException("The translation model did not answer in time.", exception);
        }
    }

    /// <summary>
    /// Sends the request again when the model crashed. This happens while it starts on a computer with little free
    /// memory, and usually works a moment later, when Windows has enlarged its page file.
    /// </summary>
    private async Task<HttpResponseMessage> SendAsync(JsonObject body, string model, CancellationToken cancellationToken)
    {
        for (var start = 1; ; start++)
        {
            var response = await httpClient.PostAsJsonAsync("api/chat", body, cancellationToken);
            if (response.StatusCode is not HttpStatusCode.InternalServerError || start == MaxStarts
                || !(await response.Content.ReadAsStringAsync(cancellationToken))
                    .Contains(CrashedModelError, StringComparison.Ordinal))
            {
                return response;
            }

            response.Dispose();
            logger.LogWarning(
                "The translation model {Model} crashed in start {Start} of {MaxStarts}", model, start, MaxStarts);
            await Task.Delay(options.Value.RestartDelay, cancellationToken);
        }
    }

    private static JsonObject CreateBody(TranslationRequest request, TranslationModelOptions model)
    {
        var isGeneral = model.PromptStyle is PromptStyle.General;
        var messages = new JsonArray();
        if (isGeneral)
        {
            messages.Add(Message("system", TranslationPrompts.GeneralInstruction(request.Source, request.Target)));
        }

        messages.Add(Message("user", model.PromptStyle switch
        {
            PromptStyle.General => TranslationPrompts.GeneralInput(request.Text, model.UseContext ? request.Context : []),
            PromptStyle.Plain => TranslationPrompts.Plain(request.Text, request.Source, request.Target),
            _ => TranslationPrompts.TranslateGemma(request.Text, request.Source, request.Target),
        }));

        var body = new JsonObject
        {
            ["model"] = model.Name,
            ["messages"] = messages,
            ["stream"] = false,
            ["options"] = new JsonObject
            {
                // The first attempt is always the same. A retry has to vary, or it would repeat the refused answer.
                ["temperature"] = request.Attempt == 1 ? 0 : RetryTemperature,
                ["seed"] = request.Attempt,
                ["num_predict"] = MaxAnswerTokens,

                // Reads the weights from the file instead of a copy, which saves about 2 GB of memory.
                ["use_mmap"] = true,
            },
        };
        if (model.PromptStyle is not PromptStyle.TranslateGemma)
        {
            body["think"] = false;
        }

        if (isGeneral)
        {
            body["format"] = JsonNode.Parse(
                """{"type":"object","properties":{"translation":{"type":"string"}},"required":["translation"]}""");
        }

        return body;
    }

    private static JsonObject Message(string role, string content) => new() { ["role"] = role, ["content"] = content };

    /// <summary>An unreadable answer counts as an empty one, which is refused and tried again.</summary>
    private static string ReadTranslation(string content)
    {
        try
        {
            return JsonNode.Parse(content)?["translation"]?.GetValue<string>() ?? string.Empty;
        }
        catch (Exception exception) when (exception is JsonException or InvalidOperationException)
        {
            return string.Empty;
        }
    }

    private sealed record ChatResponse(ChatMessage? Message);

    private sealed record ChatMessage(string? Content);
}
