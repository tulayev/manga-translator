namespace MangaTranslator.Application.Imaging;

/// <summary>A freely shaped set of page pixels inside a box.</summary>
public sealed class PixelMask(PixelBox box)
{
    private readonly bool[] _pixels = new bool[box.Area];

    public PixelBox Box { get; } = box;

    /// <summary>Reads or changes a pixel by its position on the page. Pixels outside the box are never part of the mask.</summary>
    public bool this[int x, int y]
    {
        get => Box.Contains(x, y) && _pixels[Index(x, y)];
        set => _pixels[Index(x, y)] = value;
    }

    public static PixelMask Filled(PixelBox box)
    {
        var mask = new PixelMask(box);
        Array.Fill(mask._pixels, true);
        return mask;
    }

    public int Count() => _pixels.Count(isSet => isSet);

    private int Index(int x, int y) => ((y - Box.Y) * Box.Width) + x - Box.X;
}
