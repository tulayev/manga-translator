using System.Collections.Concurrent;
using MangaTranslator.Application.Imaging;
using MangaTranslator.Application.Reading;
using MangaTranslator.Domain.Projects;
using MangaTranslator.Infrastructure.Configuration;
using MangaTranslator.Infrastructure.Imaging;
using Microsoft.Extensions.Options;
using RapidOcrNet;

namespace MangaTranslator.Infrastructure.Reading;

/// <summary>Reads printed text in many languages. Each writing system has its own model.</summary>
public sealed class GeneralTextReader(IOptions<ModelFileOptions> options) : IDisposable
{
    private const int CropMargin = 6;

    // Lettering on smaller pages is enlarged to about the size it has at this page width.
    private const double ReadablePageWidth = 1800;
    private const double MaxEnlargement = 2;

    // Specks and bits of the drawing beside a text are often read as one unsure character.
    private const double MinSingleCharacterConfidence = 0.6;

    // Taller than this in relation to its width, a line of several characters is a vertical column.
    private const double VerticalRatio = 1.5;

    private static readonly RapidOcrOptions ReadingOptions = RapidOcrOptions.Default with
    {
        DoAngle = false, // Manga text is never upside down.
        TextScore = 0,   // Doubtful readings are reported and marked for review instead of being lost.
    };

    private readonly ConcurrentDictionary<string, ReleasableModel<RapidOcr>> _readers = new();

    public IReadOnlyList<IReadOnlyList<OcrFragment>> Read(
        PageImage page, IReadOnlyList<PixelBox> regions, Language language, CancellationToken cancellationToken)
    {
        var model = ModelFor(language);
        return [.. regions.Select(region => ReadRegion(page, region, model, cancellationToken))];
    }

    public void ReleaseModels()
    {
        foreach (var reader in _readers.Values)
        {
            reader.Release();
        }
    }

    public void Dispose() => ReleaseModels();

    private static string ModelFor(Language language) => language switch
    {
        Language.English => "english",
        Language.Uzbek => "latin",
        Language.Russian => "eslav",
        Language.Korean => "korean",
        _ => "chinese",
    };

    private List<OcrFragment> ReadRegion(
        PageImage page, PixelBox region, string model, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var crop = region.Inflate(CropMargin, CropMargin).Intersect(page.Bounds);
        var scale = Math.Clamp(ReadablePageWidth / Math.Min(page.Width, page.Height), 1, MaxEnlargement);
        using var bitmap = page.ToBitmap(crop, scale);
        var result = ReaderFor(model).Detect(bitmap, ReadingOptions);
        var fragments = result.TextBlocks
            .Where(line => !string.IsNullOrWhiteSpace(line.Text))
            .Select(line =>
            {
                var box = PixelBox.FromEdges(
                        crop.X + (int)(line.BoxPoints.Min(point => point.X) / scale),
                        crop.Y + (int)(line.BoxPoints.Min(point => point.Y) / scale),
                        crop.X + (int)(line.BoxPoints.Max(point => point.X) / scale),
                        crop.Y + (int)(line.BoxPoints.Max(point => point.Y) / scale))
                    .Intersect(page.Bounds);
                var confidence = line.CharScores is { Length: > 0 } scores ? scores.Average() : 0;
                var isVertical = line.Text.Trim().Length > 1 && box.Height > box.Width * VerticalRatio;
                return new OcrFragment(line.Text.Trim(), confidence, box, isVertical);
            })
            .ToList();
        return fragments.Count == 1
            ? fragments
            : fragments.FindAll(fragment =>
                fragment.Text.Length > 1 || fragment.Confidence >= MinSingleCharacterConfidence);
    }

    private RapidOcr ReaderFor(string model) => _readers.GetOrAdd(model, name => new ReleasableModel<RapidOcr>(() =>
    {
        var bundled = Path.Combine(AppContext.BaseDirectory, "ocr");
        var folder = Path.Combine(options.Value.RootPath, "ocr", "general", name);
        var reader = new RapidOcr();
        reader.InitModels(
            Path.Combine(bundled, "ch_PP-OCRv5_mobile_det.onnx"),
            Path.Combine(bundled, "ch_PP-LCNet_x0_25_textline_ori_cls_mobile.onnx"),
            Path.Combine(folder, "rec.onnx"),
            Path.Combine(folder, "dict.txt"));
        return reader;
    })).Value;
}
