using MangaTranslator.Application.Imports;
using MangaTranslator.Application.Projects;
using MangaTranslator.Domain.Projects;
using SkiaSharp;

namespace MangaTranslator.Infrastructure.Imports;

public sealed class SkiaImageInspector(UploadLimits limits) : IImageInspector
{
    public ImageInspection Inspect(ReadOnlyMemory<byte> image)
    {
        using var data = SKData.CreateCopy(image.Span);
        using var codec = SKCodec.Create(data);
        if (codec is null)
        {
            return new ImageInspection(SkipReason.DamagedImage);
        }

        var info = codec.Info;
        if ((long)info.Width * info.Height > limits.MaxImagePixels
            || Math.Max(info.Width, info.Height) > limits.MaxImageSide)
        {
            return new ImageInspection(SkipReason.TooManyPixels);
        }

        if (Math.Min(info.Width, info.Height) < limits.MinImageSide)
        {
            return new ImageInspection(SkipReason.TooSmall);
        }

        if (codec.FrameCount > 1)
        {
            return new ImageInspection(SkipReason.Animated);
        }

        using var bitmap = new SKBitmap(info);
        if (codec.GetPixels(info, bitmap.GetPixels()) != SKCodecResult.Success)
        {
            return new ImageInspection(SkipReason.DamagedImage);
        }

        return IsTurnedSideways(codec.EncodedOrigin)
            ? new ImageInspection(null, info.Height, info.Width)
            : new ImageInspection(null, info.Width, info.Height);
    }

    private static bool IsTurnedSideways(SKEncodedOrigin origin) =>
        origin is SKEncodedOrigin.LeftTop or SKEncodedOrigin.RightTop
            or SKEncodedOrigin.RightBottom or SKEncodedOrigin.LeftBottom;
}
