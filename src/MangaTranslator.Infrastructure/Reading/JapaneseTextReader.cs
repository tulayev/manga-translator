using System.Text;
using MangaTranslator.Application.Imaging;
using MangaTranslator.Application.Reading;
using MangaTranslator.Infrastructure.Configuration;
using MangaTranslator.Infrastructure.Imaging;
using Microsoft.Extensions.Options;
using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;

namespace MangaTranslator.Infrastructure.Reading;

/// <summary>Reads whole blocks of Japanese manga text, vertical or horizontal, and ignores pronunciation hints.</summary>
public sealed class JapaneseTextReader : IDisposable
{
    private const int InputSize = 224;
    private const int MaxTokens = 300;
    private const int StartToken = 2;
    private const int EndToken = 3;
    private const int FirstTextToken = 5;
    private const int CropMargin = 4;

    private readonly Lazy<InferenceSession> _encoder;
    private readonly Lazy<InferenceSession> _decoder;
    private readonly Lazy<string[]> _vocabulary;

    public JapaneseTextReader(IOptions<ModelFileOptions> options)
    {
        string PathOf(string file) => Path.Combine(options.Value.RootPath, "ocr", "japanese", file);
        _encoder = new(() => new InferenceSession(PathOf("encoder_model.onnx")));
        _decoder = new(() => new InferenceSession(PathOf("decoder_model.onnx")));
        _vocabulary = new(() => File.ReadAllLines(PathOf("vocab.txt")));
    }

    public OcrFragment? Read(PageImage page, PixelBox region, CancellationToken cancellationToken)
    {
        using var bitmap = page.ToBitmap(region.Inflate(CropMargin, CropMargin).Intersect(page.Bounds));
        var pixels = bitmap.ToModelInput(InputSize, value => (value / 127.5f) - 1);
        using var encoded = _encoder.Value.Run(
        [
            NamedOnnxValue.CreateFromTensor("pixel_values", new DenseTensor<float>(pixels, [1, 3, InputSize, InputSize])),
        ]);
        var image = encoded.Single().AsTensor<float>().ToDenseTensor();

        List<long> tokens = [StartToken];
        var totalConfidence = 0.0;
        while (tokens.Count <= MaxTokens)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var (token, confidence) = NextToken(tokens, image);
            totalConfidence += confidence;
            tokens.Add(token);
            if (token == EndToken)
            {
                break;
            }
        }

        var text = ToText(tokens);
        return text.Length == 0
            ? null
            : new OcrFragment(text, totalConfidence / (tokens.Count - 1), region, region.Height > region.Width);
    }

    public void Dispose()
    {
        foreach (var session in new[] { _encoder, _decoder }.Where(session => session.IsValueCreated))
        {
            session.Value.Dispose();
        }
    }

    private (int Token, double Confidence) NextToken(List<long> tokens, DenseTensor<float> image)
    {
        using var result = _decoder.Value.Run(
        [
            NamedOnnxValue.CreateFromTensor("input_ids", new DenseTensor<long>(tokens.ToArray(), [1, tokens.Count])),
            NamedOnnxValue.CreateFromTensor("encoder_hidden_states", image),
        ]);
        var logits = result.Single().AsTensor<float>().ToDenseTensor();
        var last = logits.Buffer.Span[^logits.Dimensions[2]..];

        var best = 0;
        for (var token = 1; token < last.Length; token++)
        {
            best = last[token] > last[best] ? token : best;
        }

        var sum = 0.0;
        foreach (var logit in last)
        {
            sum += Math.Exp(logit - last[best]);
        }

        return (best, 1 / sum);
    }

    private string ToText(IEnumerable<long> tokens)
    {
        var text = new StringBuilder();
        foreach (var token in tokens.Where(token => token >= FirstTextToken))
        {
            var part = _vocabulary.Value[token];
            text.Append(part.StartsWith("##", StringComparison.Ordinal) ? part[2..] : part);
        }

        return text.Replace("…", "...").Replace("．", ".").ToString();
    }
}
