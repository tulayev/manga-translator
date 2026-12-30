using MangaTranslator.Application.Imaging;
using MangaTranslator.Application.Reading;
using MangaTranslator.Domain.Projects;

namespace MangaTranslator.UnitTests.Reading;

[Trait("Requirement", "FR-003-06")]
public sealed class TextBlockGrouperTests
{
    private static readonly PixelBox Bubble = new(0, 0, 200, 300);

    [Fact]
    [Trait("Requirement", "FR-003-08")]
    public void Keeps_all_lines_of_a_block_in_order_with_their_positions()
    {
        OcrFragment[] lines = [Line("BE", 40, 30), Line("DON'T", 10, 30), Line("AFRAID,", 10, 55), Line("DENJI!", 10, 80)];

        var block = Assert.Single(Group(Language.English, (Region(10, 30, 100, 75), lines)));

        Assert.Equal("DON'T BE AFRAID, DENJI!", block.SourceText);
        Assert.Equal([lines[1], lines[0], lines[2], lines[3]], block.Fragments);
        Assert.NotEqual(Guid.Empty, block.Id);
    }

    [Fact]
    public void Reads_vertical_columns_from_right_to_left()
    {
        OcrFragment[] columns =
        [
            new("死んでいる", 0.9, new PixelBox(20, 10, 22, 120), true),
            new("お前はもう", 0.9, new PixelBox(60, 10, 22, 120), true),
        ];

        Assert.Equal(
            "お前はもう死んでいる",
            Assert.Single(Group(Language.Japanese, (Region(20, 10, 62, 120), columns))).SourceText);
    }

    [Fact]
    public void Joins_a_word_that_was_divided_at_the_end_of_a_line() =>
        Assert.Equal(
            "UNBELIEVABLE THING", TextBlockGrouper.JoinText(
                [Line("UNBELIEV-", 0, 0), Line("ABLE THING", 0, 20)], Language.English));

    [Theory]
    [InlineData("WAIT..!", "WAIT...!")]
    [InlineData("SO....", "SO...")]
    [InlineData("Что?..", "Что?..")]
    [InlineData("END.", "END.")]
    public void Restores_dots_lost_in_reading(string read, string expected) =>
        Assert.Equal(expected, TextBlockGrouper.JoinText([Line(read, 0, 0)], Language.English));

    [Fact]
    public void Joins_nearby_parts_of_one_bubble_but_not_distant_ones()
    {
        var blocks = Group(
            Language.English,
            (Region(10, 10, 100, 20), [Line("WAIT", 10, 10)]),
            (Region(10, 40, 100, 20), [Line("FOR ME", 10, 40)]),
            (Region(10, 200, 100, 20), [Line("NO", 10, 200)]));

        Assert.Equal(["WAIT FOR ME", "NO"], blocks.Select(block => block.SourceText));
    }

    [Fact]
    public void Never_joins_texts_of_different_bubbles()
    {
        var second = Region(10, 32, 100, 20) with { Bubble = new PixelBox(0, 31, 200, 100) };

        Assert.Equal(2, Group(
            Language.English,
            (Region(10, 10, 100, 20), [Line("YES", 10, 10)]),
            (second, [Line("NO", 10, 32)])).Count);
    }

    [Theory]
    [Trait("Requirement", "FR-003-07")]
    [InlineData(Language.Japanese, "top right,top left,bottom right,bottom left")]
    [InlineData(Language.English, "top left,top right,bottom left,bottom right")]
    public void Orders_bubbles_in_the_direction_of_the_language(Language language, string expected)
    {
        (TextRegion, OcrFragment[]) At(string name, int x, int y) =>
            (Region(x, y, 80, 60) with { Bubble = null }, [Line(name, x, y)]);

        var blocks = Group(
            language,
            At("bottom left", 20, 300), At("top right", 300, 35), At("bottom right", 310, 280), At("top left", 10, 20));

        Assert.Equal(
            expected.Split(','), blocks.Select(block => block.Fragments.Single().Text));
        Assert.Equal([1, 2, 3, 4], blocks.Select(block => block.Order));
    }

    private static IReadOnlyList<TextBlock> Group(
        Language language, params (TextRegion Region, OcrFragment[] Fragments)[] parts) =>
        TextBlockGrouper.Group(
            [.. parts.Select(part => part.Region)], [.. parts.Select(part => part.Fragments)], language);

    private static TextRegion Region(int x, int y, int width, int height) =>
        new(TextRegionKind.InBubble, new PixelBox(x, y, width, height), 0.9, Bubble);

    private static OcrFragment Line(string text, int x, int y) =>
        new(text, 0.9, new PixelBox(x, y, text.Length * 5, 20), false);
}
