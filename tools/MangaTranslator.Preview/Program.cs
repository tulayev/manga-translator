using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using MangaTranslator.Application.Imaging;
using MangaTranslator.Application.Pages;
using MangaTranslator.Application.Translation;
using MangaTranslator.Domain.Projects;
using MangaTranslator.Infrastructure;
using MangaTranslator.Preview;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

const string Usage = """
    Translate pages:  <target: en|ru|uz> <output folder> <image> [<image> ...] [--from <language>]
    Compare models:   compare <source: en|ja> <target: en|ru|uz> <output folder> <model> [<model> ...]
    """;

using var cancellation = new CancellationTokenSource();
Console.CancelKeyPress += (_, pressed) =>
{
    pressed.Cancel = true;
    cancellation.Cancel();
};

if (args is ["compare", var sourceCode, var targetCode, var folder, _, ..]
    && Languages.FromCode(sourceCode) is { } comparedSource && Languages.FromCode(targetCode) is { } comparedTarget)
{
    await ModelComparison.RunAsync(
        new Uri("http://localhost:11434"),
        comparedSource,
        comparedTarget,
        Directory.CreateDirectory(folder).FullName,
        args[4..],
        cancellation.Token);
    return 0;
}

var fromIndex = Array.IndexOf(args, "--from");
var source = fromIndex >= 0 ? Languages.FromCode(args.ElementAtOrDefault(fromIndex + 1)) : null;
var values = fromIndex >= 0 ? [.. args[..fromIndex], .. args.Skip(fromIndex + 2)] : args;
if (values.Length < 3 || Languages.FromCode(values[0]) is not { } target || !Languages.IsTarget(target)
    || (fromIndex >= 0 && source is null))
{
    Console.Error.WriteLine(Usage);
    return 2;
}

// The settings of the worker are used, so that the preview shows what the product will do.
var workerFolder = Path.Combine(RepositoryRoot(), "src", "MangaTranslator.Worker");
var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings { ContentRootPath = workerFolder });
builder.Services.AddLocalModels(builder.Configuration, workerFolder);
builder.Services.AddPageTranslation(builder.Configuration);
using var host = builder.Build();

var codec = host.Services.GetRequiredService<IPageImageCodec>();
var output = Directory.CreateDirectory(values[1]).FullName;
var reportOptions = new JsonSerializerOptions
{
    WriteIndented = true,
    Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    Converters = { new JsonStringEnumConverter() },
};
using var scope = host.Services.CreateScope();
var handler = scope.ServiceProvider.GetRequiredService<TranslatePageHandler>();
foreach (var path in values[2..])
{
    var page = codec.Decode(await File.ReadAllBytesAsync(path, cancellation.Token));
    try
    {
        var result = await handler.HandleAsync(page, source, target, cancellation.Token);
        var name = Path.Combine(output, $"{Path.GetFileNameWithoutExtension(path)}.{target.ToCode()}");
        await File.WriteAllBytesAsync($"{name}.png", codec.EncodePng(result.Image), cancellation.Token);
        await File.WriteAllBytesAsync(
            $"{name}.areas.png", codec.EncodePng(AreaPicture.Draw(page, result)), cancellation.Token);
        await File.WriteAllTextAsync(
            $"{name}.json",
            JsonSerializer.Serialize(
                new { result.Source, result.IsSourceCertain, result.Times, result.Blocks }, reportOptions),
            cancellation.Token);
        Console.WriteLine($"{path}: {result.Source}, {result.Blocks.Count} blocks -> {name}.png");
    }
    catch (TranslationUnavailableException exception)
    {
        Console.Error.WriteLine($"{path}: {exception.Message}");
        return 1;
    }
}

return 0;

static string RepositoryRoot()
{
    var folder = new DirectoryInfo(AppContext.BaseDirectory);
    while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "Directory.Packages.props")))
    {
        folder = folder.Parent;
    }

    return folder?.FullName ?? throw new InvalidOperationException("Run the preview from inside the repository.");
}
