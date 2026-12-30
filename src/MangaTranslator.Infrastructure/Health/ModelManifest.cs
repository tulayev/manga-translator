using System.Text.Json;

namespace MangaTranslator.Infrastructure.Health;

/// <summary>The list of required model files, shared with <c>scripts/setup-models.ps1</c>.</summary>
public sealed record ModelManifest(IReadOnlyList<ModelManifestFile> Files)
{
    public const string FileName = "manifest.json";

    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    public static async Task<ModelManifest> LoadAsync(string rootPath, CancellationToken cancellationToken)
    {
        await using var stream = File.OpenRead(Path.Combine(rootPath, FileName));
        return await JsonSerializer.DeserializeAsync<ModelManifest>(stream, SerializerOptions, cancellationToken)
            ?? throw new JsonException("The model manifest is empty.");
    }
}

public sealed record ModelManifestFile(string Path, long Size);
