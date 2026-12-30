using MangaTranslator.Application.Imaging;
using MangaTranslator.Application.Reading;
using MangaTranslator.Infrastructure.Configuration;
using MangaTranslator.Infrastructure.Imaging;
using Microsoft.Extensions.Options;
using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;

namespace MangaTranslator.Infrastructure.Reading;

/// <summary>Finds bubbles and texts with a model trained on comics, manga and webtoons.</summary>
public sealed class ComicTextRegionDetector(IOptions<ModelFileOptions> options) : ITextRegionDetector, IDisposable
{
    private const int InputSize = 640;
    private const long BubbleLabel = 0;

    // Everything above this is reported. The application decides what is certain enough to be edited.
    private const float MinScore = 0.3f;
    private const double DuplicateOverlap = 0.6;
    private const double MinShareInsideBubble = 0.7;

    private readonly Lazy<InferenceSession> _session = new(
        () => new InferenceSession(Path.Combine(options.Value.RootPath, "detection", "comic-detector.onnx")));

    public IReadOnlyList<TextRegion> Detect(PageImage page, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var detections = Run(page);
        var bubbles = RemoveDuplicates(detections.Where(detection => detection.Label == BubbleLabel));
        return [.. RemoveDuplicates(detections.Where(detection => detection.Label != BubbleLabel)).Select(text =>
        {
            var bubble = bubbles
                .Where(candidate => text.Box.CoveredBy(candidate.Box) >= MinShareInsideBubble)
                .OrderBy(candidate => candidate.Box.Area)
                .Select(candidate => (PixelBox?)candidate.Box)
                .FirstOrDefault();
            var kind = bubble is null ? TextRegionKind.Free : TextRegionKind.InBubble;
            return new TextRegion(kind, text.Box, text.Score, bubble);
        })];
    }

    public void Dispose()
    {
        if (_session.IsValueCreated)
        {
            _session.Value.Dispose();
        }
    }

    private List<Detection> Run(PageImage page)
    {
        using var bitmap = page.ToBitmap();
        var pixels = bitmap.ToModelInput(InputSize, value => value / 255f);
        using var results = _session.Value.Run(
        [
            NamedOnnxValue.CreateFromTensor("images", new DenseTensor<float>(pixels, [1, 3, InputSize, InputSize])),
            NamedOnnxValue.CreateFromTensor(
                "orig_target_sizes", new DenseTensor<long>(new long[] { page.Width, page.Height }, [1, 2])),
        ]);
        var labels = results.Single(result => result.Name == "labels").AsTensor<long>();
        var boxes = results.Single(result => result.Name == "boxes").AsTensor<float>();
        var scores = results.Single(result => result.Name == "scores").AsTensor<float>();

        var detections = new List<Detection>();
        for (var index = 0; index < scores.Dimensions[1]; index++)
        {
            var box = PixelBox.FromEdges(
                    (int)Math.Floor(boxes[0, index, 0]),
                    (int)Math.Floor(boxes[0, index, 1]),
                    (int)Math.Ceiling(boxes[0, index, 2]),
                    (int)Math.Ceiling(boxes[0, index, 3]))
                .Intersect(page.Bounds);
            if (scores[0, index] >= MinScore && !box.IsEmpty)
            {
                detections.Add(new Detection(labels[0, index], box, scores[0, index]));
            }
        }

        return detections;
    }

    private static List<Detection> RemoveDuplicates(IEnumerable<Detection> detections)
    {
        var kept = new List<Detection>();
        foreach (var detection in detections.OrderByDescending(detection => detection.Score))
        {
            if (!kept.Exists(other => detection.Box.CoveredBy(other.Box) > DuplicateOverlap
                || other.Box.CoveredBy(detection.Box) > DuplicateOverlap))
            {
                kept.Add(detection);
            }
        }

        return kept;
    }

    private sealed record Detection(long Label, PixelBox Box, float Score);
}
