using MangaTranslator.Application.Imaging;
using SkiaSharp;

namespace MangaTranslator.Infrastructure.Imaging;

public sealed class SkiaPageImageCodec : IPageImageCodec
{
    public PageImage Decode(ReadOnlyMemory<byte> file)
    {
        using var data = SKData.CreateCopy(file.Span);
        using var codec = SKCodec.Create(data) ?? throw new InvalidDataException("The file is not a readable image.");
        using var decoded = SKBitmap.Decode(codec) ?? throw new InvalidDataException("The image is damaged.");

        var isTurned = codec.EncodedOrigin >= SKEncodedOrigin.LeftTop;
        var (width, height) = isTurned ? (decoded.Height, decoded.Width) : (decoded.Width, decoded.Height);
        using var upright = new SKBitmap(SkiaImages.InfoFor(width, height));
        using (var canvas = new SKCanvas(upright))
        {
            canvas.Clear(SKColors.White); // Transparent areas are shown as paper.
            canvas.SetMatrix(UprightMatrix(codec.EncodedOrigin, width, height));
            canvas.DrawBitmap(decoded, 0, 0);
        }

        return upright.ToPageImage();
    }

    public byte[] EncodePng(PageImage image)
    {
        using var bitmap = image.ToBitmap();
        using var data = bitmap.Encode(SKEncodedImageFormat.Png, 100);
        return data.ToArray();
    }

    private static SKMatrix UprightMatrix(SKEncodedOrigin origin, int width, int height) => origin switch
    {
        SKEncodedOrigin.TopRight => new SKMatrix(-1, 0, width, 0, 1, 0, 0, 0, 1),
        SKEncodedOrigin.BottomRight => new SKMatrix(-1, 0, width, 0, -1, height, 0, 0, 1),
        SKEncodedOrigin.BottomLeft => new SKMatrix(1, 0, 0, 0, -1, height, 0, 0, 1),
        SKEncodedOrigin.LeftTop => new SKMatrix(0, 1, 0, 1, 0, 0, 0, 0, 1),
        SKEncodedOrigin.RightTop => new SKMatrix(0, -1, width, 1, 0, 0, 0, 0, 1),
        SKEncodedOrigin.RightBottom => new SKMatrix(0, -1, width, -1, 0, height, 0, 0, 1),
        SKEncodedOrigin.LeftBottom => new SKMatrix(0, 1, 0, -1, 0, height, 0, 0, 1),
        _ => SKMatrix.Identity,
    };
}
