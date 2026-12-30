namespace MangaTranslator.Application.Imaging;

/// <summary>A rectangle in page pixels. <see cref="Right"/> and <see cref="Bottom"/> lie just outside it.</summary>
public readonly record struct PixelBox(int X, int Y, int Width, int Height)
{
    public int Right => X + Width;

    public int Bottom => Y + Height;

    public double CenterX => X + (Width / 2.0);

    public double CenterY => Y + (Height / 2.0);

    public long Area => (long)Width * Height;

    public bool IsEmpty => Width <= 0 || Height <= 0;

    public static PixelBox FromEdges(int left, int top, int right, int bottom) =>
        new(left, top, Math.Max(0, right - left), Math.Max(0, bottom - top));

    public static PixelBox Around(IEnumerable<PixelBox> boxes) =>
        boxes.Aggregate((first, second) => first.Union(second));

    public PixelBox Union(PixelBox other) => FromEdges(
        Math.Min(X, other.X), Math.Min(Y, other.Y), Math.Max(Right, other.Right), Math.Max(Bottom, other.Bottom));

    public PixelBox Intersect(PixelBox other) => FromEdges(
        Math.Max(X, other.X), Math.Max(Y, other.Y), Math.Min(Right, other.Right), Math.Min(Bottom, other.Bottom));

    public PixelBox Inflate(int horizontal, int vertical) =>
        FromEdges(X - horizontal, Y - vertical, Right + horizontal, Bottom + vertical);

    public bool Contains(int x, int y) => x >= X && x < Right && y >= Y && y < Bottom;

    /// <summary>The part of this box covered by the other one, from 0 to 1.</summary>
    public double CoveredBy(PixelBox other) => IsEmpty ? 0 : (double)Intersect(other).Area / Area;

    /// <summary>The empty distance to the other box, or 0 when they touch or overlap.</summary>
    public int GapTo(PixelBox other) => Math.Max(
        Math.Max(other.X - Right, X - other.Right),
        Math.Max(Math.Max(other.Y - Bottom, Y - other.Bottom), 0));
}
