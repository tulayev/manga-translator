using MangaTranslator.Application.Imaging;
using MangaTranslator.Application.Lettering;

namespace MangaTranslator.UnitTests.Lettering;

public sealed class TextFitterTests
{
    private readonly TextFitter _fitter = new(new EvenFont());

    [Fact]
    [Trait("Requirement", "FR-005-08")]
    [Trait("Requirement", "NFR-10")]
    public void Longer_text_is_never_larger_and_every_line_stays_inside_a_round_bubble()
    {
        var bubble = Oval(200, 160);

        var sizes = new[] { "NO!", "I WILL COME WITH YOU", "I WILL COME WITH YOU, NO MATTER WHAT THE OTHERS SAY ABOUT IT" }
            .Select(text => Fit(text, bubble, maxSize: 40)!)
            .Select(fitted =>
            {
                Assert.All(fitted.Lines, line => AssertInside(line, fitted.FontSize, bubble));
                return fitted.FontSize;
            })
            .ToList();

        Assert.Equal(40, sizes[0]);
        Assert.Equal(sizes.OrderDescending(), sizes);
    }

    [Fact]
    [Trait("Requirement", "FR-005-09")]
    public void Breaks_between_words_into_even_lines()
    {
        var fitted = Fit("ONE TWO SIX TEN", PixelMask.Filled(new PixelBox(0, 0, 130, 200)), maxSize: 20)!;

        Assert.Equal(["ONE TWO", "SIX TEN"], fitted.Lines.Select(line => line.Text));
    }

    [Fact]
    [Trait("Requirement", "FR-005-09")]
    public void Divides_a_word_only_when_it_does_not_fit_otherwise()
    {
        var narrow = PixelMask.Filled(new PixelBox(0, 0, 60, 200));

        var fitted = Fit("ДОСТОПРИМЕЧАТЕЛЬНОСТЬ", narrow, maxSize: 20)!;

        Assert.True(fitted.Lines.Count > 1);
        Assert.All(fitted.Lines.SkipLast(1), line => Assert.EndsWith("-", line.Text));
        Assert.Equal("ДОСТОПРИМЕЧАТЕЛЬНОСТЬ", string.Concat(fitted.Lines.Select(line => line.Text.TrimEnd('-'))));
        Assert.DoesNotContain(Fit("ДОМА ТЕПЛО", narrow, maxSize: 20)!.Lines, line => line.Text.Contains('-'));
    }

    [Fact]
    [Trait("Requirement", "FR-005-10")]
    [Trait("Requirement", "NFR-10")]
    public void Reports_text_that_does_not_fit() =>
        Assert.Null(Fit(
            string.Join(' ', Enumerable.Repeat("WORD", 60)), PixelMask.Filled(new PixelBox(0, 0, 60, 60)), maxSize: 20));

    private static void AssertInside(FittedLine line, double size, PixelMask area)
    {
        var halfWidth = EvenFont.Width * line.Text.Length * size / 2;
        foreach (var x in new[] { line.CenterX - halfWidth, line.CenterX + halfWidth })
        {
            Assert.True(area[(int)x, (int)line.Baseline]);
            Assert.True(area[(int)x, (int)(line.Baseline - (EvenFont.Height * size))]);
        }
    }

    private static PixelMask Oval(int width, int height)
    {
        var mask = new PixelMask(new PixelBox(0, 0, width, height));
        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                var (dx, dy) = ((x - (width / 2.0)) / (width / 2.0), (y - (height / 2.0)) / (height / 2.0));
                mask[x, y] = (dx * dx) + (dy * dy) < 1;
            }
        }

        return mask;
    }

    private FittedText? Fit(string text, PixelMask area, double maxSize) => _fitter.Fit(
        text, area, [(area.Box.CenterX, area.Box.CenterY)], minFontSize: 8, maxSize, CancellationToken.None);

    /// <summary>A font in which every character is equally wide.</summary>
    private sealed class EvenFont : ITextMeasurer
    {
        public const double Width = 0.6;
        public const double Height = 0.7;

        public double CapitalHeight => Height;

        public double WidthOf(string text) => text.Length * Width;

        public bool HasAllCharacters(string text) => true;
    }
}
