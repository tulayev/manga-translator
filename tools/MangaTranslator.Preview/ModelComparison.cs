using System.Diagnostics;
using System.Text.Encodings.Web;
using System.Text.Json;
using MangaTranslator.Application.Imaging;
using MangaTranslator.Application.Reading;
using MangaTranslator.Application.Translation;
using MangaTranslator.Domain.Projects;
using MangaTranslator.Infrastructure.Configuration;
using MangaTranslator.Infrastructure.Translation;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace MangaTranslator.Preview;

/// <summary>Translates fixed lines with several models and writes a page to rate them that does not show which model wrote what.</summary>
internal static class ModelComparison
{
    private const string Refused = "(refused)";

    /// <summary>A model with more refused lines cannot reach the required 80%, so its lines need no rating.</summary>
    private const double MaxRefusedShare = 0.2;

    private static readonly JsonSerializerOptions KeyFormat = new()
    {
        WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private sealed record Candidate(string Model, PromptStyle Style, bool UseContext)
    {
        public string Name => $"{Model}{(UseContext ? ", with page context" : ", line alone")}{(Style is PromptStyle.Plain ? ", plain prompt" : string.Empty)}";
    }

    public static async Task RunAsync(
        Uri ollama, Language source, Language target, string output, string[] models, CancellationToken cancellationToken)
    {
        var lines = JsonSerializer.Deserialize<Dictionary<string, string[][]>>(
            await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "comparison-lines.json"), cancellationToken))!;
        var pages = lines[source.ToString()];
        var results = new List<(Candidate Candidate, List<string> Lines, double SecondsPerLine)>();
        foreach (var candidate in models.SelectMany(CandidatesFor))
        {
            using var client = new HttpClient { BaseAddress = ollama, Timeout = TimeSpan.FromMinutes(5) };
            var translator = CreateTranslator(client, candidate, target);

            // Loading the model is not part of the time per line.
            await translator.TranslateAsync(BlocksOf(["Good morning, everyone!"]), source, target, cancellationToken);
            var clock = Stopwatch.StartNew();
            var translations = new List<string>();
            foreach (var page in pages)
            {
                var blocks = await translator.TranslateAsync(BlocksOf(page), source, target, cancellationToken);
                translations.AddRange(blocks.Select(block => block.Translation ?? Refused));
            }

            var seconds = clock.Elapsed.TotalSeconds / translations.Count;
            results.Add((candidate, translations, seconds));
            Console.WriteLine($"{candidate.Name}: {seconds:F1} s per line, {translations.Count(line => line == Refused)} refused");
        }

        await WriteAsync(results, [.. pages.SelectMany(page => page)], source, target, output, cancellationToken);
    }

    private static IEnumerable<Candidate> CandidatesFor(string model) =>
        model.StartsWith("translategemma", StringComparison.OrdinalIgnoreCase)
            ? [new Candidate(model, PromptStyle.TranslateGemma, false)]
            : 
            [
                new Candidate(model, PromptStyle.General, false),
                new Candidate(model, PromptStyle.General, true),
                new Candidate(model, PromptStyle.Plain, false),
            ];

    private static BlockTranslator CreateTranslator(HttpClient client, Candidate candidate, Language target)
    {
        var options = new OllamaOptions
        {
            ModelsByTargetLanguage =
            {
                [target.ToCode()] = new TranslationModelOptions
                {
                    Name = candidate.Model, PromptStyle = candidate.Style, UseContext = candidate.UseContext,
                },
            },
        };
        return new BlockTranslator(
            new OllamaTranslationService(client, Options.Create(options), NullLogger<OllamaTranslationService>.Instance),
            NullLogger<BlockTranslator>.Instance);
    }

    private static List<TextBlock> BlocksOf(IReadOnlyList<string> texts) =>
        [.. texts.Select((text, index) => new TextBlock(
            Guid.NewGuid(), index + 1, TextRegionKind.Free, new PixelBox(0, 0, 1, 1), null, text, 1, 1, []))];

    /// <summary>Writes a rating page, and separately which model wrote which translation.</summary>
    private static async Task WriteAsync(
        List<(Candidate Candidate, List<string> Lines, double SecondsPerLine)> results,
        List<string> sources,
        Language source,
        Language target,
        string output,
        CancellationToken cancellationToken)
    {
        var id = $"{source.ToCode()}-{target.ToCode()}";
        var rated = results.FindAll(result => result.Lines.Count(line => line == Refused) <= sources.Count * MaxRefusedShare);
        var lines = sources.Select((text, index) =>
        {
            var translations = rated.Select(result => result.Lines[index]).Where(line => line != Refused).Distinct().ToArray();
            Random.Shared.Shuffle(translations);
            return new
            {
                Source = text,
                Entries = translations
                    .Select((translation, position) => new { Id = $"{index + 1}{(char)('a' + position)}", Text = translation })
                    .ToList(),
            };
        }).ToList();
        var key = results.Select(result => new
        {
            result.Candidate.Name,
            SecondsPerLine = Math.Round(result.SecondsPerLine, 1),
            Refused = result.Lines.Count(line => line == Refused),
            IsRated = rated.Contains(result),
            Entries = lines.SelectMany((line, index) =>
                line.Entries.Where(entry => entry.Text == result.Lines[index]).Select(entry => entry.Id)),
            result.Lines,
        });

        var template = await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "rating-page.html"), cancellationToken);
        // The default encoder escapes HTML characters, so model output cannot break out of the script.
        var data = JsonSerializer.Serialize(new { Id = id, Title = $"{source} to {target}", Lines = lines }, JsonSerializerOptions.Web);
        await File.WriteAllTextAsync(
            Path.Combine(output, $"rate.{id}.html"), template.Replace("/*DATA*/null", data), cancellationToken);
        await File.WriteAllTextAsync(
            Path.Combine(output, $"key.{id}.json"), JsonSerializer.Serialize(key, KeyFormat), cancellationToken);
    }
}
