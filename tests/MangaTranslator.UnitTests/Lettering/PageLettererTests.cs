using MangaTranslator.Application.Imaging;
using MangaTranslator.Application.Lettering;
using MangaTranslator.Application.Reading;
using MangaTranslator.Infrastructure.Imaging;
using MangaTranslator.Infrastructure.Lettering;
using MangaTranslator.Tests.Shared;

namespace MangaTranslator.UnitTests.Lettering;

/// <summary>Runs the real cleanup and drawing on small pages and checks which pixels change.</summary>
public sealed class PageLettererTests : IDisposable
{
    private static readonly PixelBox Bubble = new(100, 80, 220, 160);

    private readonly SkiaTranslatedTextRenderer _renderer = new();
    private readonly OpenCvImageCleanupService _cleanup = new();

    [Fact]
    [Trait("Requirement", "FR-005-02")]
    [Trait("Requirement", "FR-005-03")]
    [Trait("Requirement", "NFR-04")]
    public void Lettering_disappears_and_border_and_artwork_stay()
    {
        using var empty = new DrawnPage(420, 320);
        var expected = empty.Artwork(0, 0, 420, 320).Bubble(Bubble).ToPage();
        using var drawing = new DrawnPage(420, 320);
        var text = drawing.Artwork(0, 0, 420, 320).Bubble(Bubble).Text(Bubble.CenterX, Bubble.CenterY, 30, "DON'T BE", "AFRAID!");

        var assessment = _cleanup.Assess(drawing.ToPage(), Block(text, Bubble, "НЕ БОЙСЯ!"), []);
        var cleaned = _cleanup.Apply(drawing.ToPage(), [assessment.Plan!]);

        Assert.Equal(expected.Pixels, cleaned.Pixels);
    }

    [Theory]
    [Trait("Requirement", "FR-005-06")]
    [InlineData("Нет!")]
    [InlineData("Я пойду с тобой")]
    [InlineData("Я пойду с тобой, что бы ни говорили об этом все остальные")]
    public void New_text_keeps_a_margin_to_the_border(string translation)
    {
        using var drawing = new DrawnPage(420, 320);
        var text = drawing.Artwork(0, 0, 420, 320).Bubble(Bubble).Text(Bubble.CenterX, Bubble.CenterY, 26, "HELLO", "THERE");
        var page = drawing.ToPage();
        var plan = _cleanup.Assess(page, Block(text, Bubble, translation), []).Plan!;

        var result = Letter(page, Block(text, Bubble, translation));

        Assert.NotNull(result.Blocks.Single().FontSize);
        var cleaned = _cleanup.Apply(page, [plan]);
        Assert.All(Changes(cleaned, result.Image), pixel => Assert.True(plan.UsableArea[pixel.X, pixel.Y]));
    }

    [Fact]
    [Trait("Requirement", "FR-005-01")]
    [Trait("Requirement", "FR-005-16")]
    public void Only_the_translated_block_changes()
    {
        using var drawing = new DrawnPage(600, 200);
        var first = drawing.Text(120, 100, 30, "HELLO");
        var second = drawing.Text(460, 100, 30, "WAIT");
        var page = drawing.ToPage();

        var result = Letter(
            page, Block(first, null, "Привет"), Block(second, null, null).MarkForReview(ReviewReason.ReadWithLowConfidence));

        Assert.All(Changes(page, result.Image), pixel => Assert.True(pixel.X < 300));
        var (changed, kept) = (result.Blocks[0], result.Blocks[1]);
        Assert.Equal((CleanupMethod.PlainFill, 1), (changed.Method, changed.LineCount));
        Assert.NotNull(changed.FontSize);
        Assert.Null(kept.Method);
        Assert.Equal([ReviewReason.ReadWithLowConfidence], kept.Block.ReviewReasons);
    }

    [Fact]
    [Trait("Requirement", "FR-005-05")]
    public void Text_mixed_with_artwork_stays()
    {
        using var drawing = new DrawnPage(400, 200);
        var text = drawing.Artwork(0, 0, 400, 200).Text(200, 100, 40, "TITLE");
        var page = drawing.ToPage();

        var result = Letter(page, Block(text, null, "Название"));

        Assert.True(result.Blocks.Single().Block.NeedsReview);
        Assert.Equal(page.Pixels, result.Image.Pixels);
    }

    [Fact]
    [Trait("Requirement", "FR-005-07")]
    public void Neighbouring_texts_do_not_overlap()
    {
        using var drawing = new DrawnPage(500, 200);
        var first = drawing.Text(170, 100, 30, "THINK", "HAPPY");
        var second = drawing.Text(300, 100, 30, "THOUGHTS", "NOW");
        var page = drawing.ToPage();
        var (one, two) = (Block(first, null, "Думай"), Block(second, null, "о хорошем сейчас"));

        var onlyFirst = Changes(page, Letter(page, one, two with { Translation = null }).Image).ToHashSet();
        var onlySecond = Changes(page, Letter(page, one with { Translation = null }, two).Image);

        Assert.NotEmpty(onlyFirst);
        Assert.DoesNotContain(onlySecond, onlyFirst.Contains);
    }

    [Fact]
    [Trait("Requirement", "FR-005-10")]
    public void The_original_stays_when_the_translation_does_not_fit()
    {
        using var drawing = new DrawnPage(420, 320);
        var text = drawing.Bubble(Bubble).Text(Bubble.CenterX, Bubble.CenterY, 30, "NO!");
        var page = drawing.ToPage();

        var result = Letter(page, Block(text, Bubble, string.Join(' ', Enumerable.Repeat("слово", 200))));

        Assert.Equal([ReviewReason.TextDoesNotFit], result.Blocks.Single().Block.ReviewReasons);
        Assert.Equal(page.Pixels, result.Image.Pixels);
    }

    [Fact]
    [Trait("Requirement", "FR-005-15")]
    [Trait("Requirement", "FR-005-17")]
    [Trait("Requirement", "NFR-03")]
    [Trait("Requirement", "NFR-05")]
    public void The_same_page_gives_the_same_file_and_the_source_is_not_changed()
    {
        using var drawing = new DrawnPage(420, 320);
        var text = drawing.Bubble(Bubble).Text(Bubble.CenterX, Bubble.CenterY, 30, "HELLO");
        var codec = new SkiaPageImageCodec();
        var page = drawing.ToPage();
        var original = (byte[])page.Pixels.Clone();

        var first = codec.EncodePng(Letter(page, Block(text, Bubble, "Привет")).Image);
        var second = codec.EncodePng(Letter(page, Block(text, Bubble, "Привет")).Image);

        Assert.Equal(first, second);
        Assert.Equal(original, page.Pixels);
        var decoded = codec.Decode(first);
        Assert.Equal((420, 320), (decoded.Width, decoded.Height));
        Assert.Equal(Letter(page, Block(text, Bubble, "Привет")).Image.Pixels, decoded.Pixels);
    }

    [Theory]
    [Trait("Requirement", "FR-005-11")]
    [Trait("Requirement", "FR-005-12")]
    [Trait("Requirement", "NFR-11")]
    [InlineData("ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789")]
    [InlineData("АБВГДЕЁЖЗИЙКЛМНОПРСТУФХЦЧШЩЪЫЬЭЮЯ")]
    [InlineData("OʻGʻSHCH SANʼAT .,!?…:;-–—()\"'«»“”„‘’")]
    public void The_font_has_every_letter(string characters) => Assert.True(_renderer.HasAllCharacters(characters));

    [Theory]
    [Trait("Requirement", "NFR-11")]
    [InlineData("QOʻRQMA", "QORQMA")]
    [InlineData("GʻOZ", "GOZ")]
    public void The_uzbek_sign_leaves_no_gap_in_a_word(string word, string withoutSign) =>
        Assert.InRange(_renderer.WidthOf(word) - _renderer.WidthOf(withoutSign), 0.1, 0.3);

    [Fact]
    [Trait("Requirement", "FR-005-11")]
    public void Text_is_drawn_in_capitals()
    {
        using var drawing = new DrawnPage(420, 320);
        var text = drawing.Bubble(Bubble).Text(Bubble.CenterX, Bubble.CenterY, 30, "HELLO");
        var page = drawing.ToPage();

        Assert.Equal(
            Letter(page, Block(text, Bubble, "ЩЁТКА, GʻOZ OʻTDI")).Image.Pixels,
            Letter(page, Block(text, Bubble, "Щётка, gʻoz oʻtdi")).Image.Pixels);
    }

    [Fact]
    [Trait("Requirement", "FR-005-12")]
    public void A_missing_character_is_reported_instead_of_drawn()
    {
        using var drawing = new DrawnPage(420, 320);
        var text = drawing.Bubble(Bubble).Text(Bubble.CenterX, Bubble.CenterY, 30, "HELLO");

        Assert.Equal(
            [ReviewReason.MissingCharacter],
            Letter(drawing.ToPage(), Block(text, Bubble, "Привет 漢")).Blocks.Single().Block.ReviewReasons);
    }

    public void Dispose() => _renderer.Dispose();

    private static TextBlock Block(PixelBox text, PixelBox? bubble, string? translation) => new(
        Guid.NewGuid(), 1, bubble is null ? TextRegionKind.Free : TextRegionKind.InBubble, text, bubble, "source", 1, 1, [])
    {
        Translation = translation,
    };

    private static IEnumerable<(int X, int Y)> Changes(PageImage before, PageImage after) =>
        Enumerable.Range(0, before.Width * before.Height)
            .Where(index => !before.Pixels.AsSpan(index * 4, 4).SequenceEqual(after.Pixels.AsSpan(index * 4, 4)))
            .Select(index => (index % before.Width, index / before.Width));

    private LetteredPage Letter(PageImage page, params TextBlock[] blocks) =>
        new PageLetterer(_cleanup, _renderer, new LetteringLimits()).Letter(page, blocks, CancellationToken.None);
}
