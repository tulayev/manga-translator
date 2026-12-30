namespace MangaTranslator.Application.Imaging;

/// <summary>A decoded page: four bytes per pixel in the order red, green, blue, alpha, without gaps between rows.</summary>
/// <remarks>Treat the pixels as read-only. Changes are made on a <see cref="Copy"/>.</remarks>
public sealed class PageImage
{
    public const int BytesPerPixel = 4;

    public PageImage(int width, int height, byte[] pixels)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        if (pixels.Length != (long)width * height * BytesPerPixel)
        {
            throw new ArgumentException("The pixel data does not match the image size.", nameof(pixels));
        }

        (Width, Height, Pixels) = (width, height, pixels);
    }

    public int Width { get; }

    public int Height { get; }

    public byte[] Pixels { get; }

    public PixelBox Bounds => new(0, 0, Width, Height);

    public PageImage Copy() => new(Width, Height, (byte[])Pixels.Clone());
}

public readonly record struct PixelColor(byte Red, byte Green, byte Blue)
{
    public static readonly PixelColor Black = new(0, 0, 0);
    public static readonly PixelColor White = new(255, 255, 255);

    public bool IsDark => (0.299 * Red) + (0.587 * Green) + (0.114 * Blue) < 128;
}
