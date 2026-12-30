using MangaTranslator.Application.Projects;

namespace MangaTranslator.UnitTests.Projects;

[Trait("Requirement", "FR-002-06")]
public sealed class NaturalPathComparerTests
{
    [Theory]
    [InlineData("page1.png", "page2.png", "page10.png")]
    [InlineData("page001.png", "page2.png", "page010.png")]
    [InlineData("ch2/page9.png", "ch10/page1.png")]
    [InlineData("ch 1/9.png", "ch 1 extra/1.png")]
    [InlineData("Page1.png", "page2.png", "PAGE3.png")]
    [InlineData("99999999999999999999998.png", "99999999999999999999999.png")]
    public void Orders_numbers_by_value_and_folders_before_names(params string[] expected)
    {
        var shuffled = expected.Reverse();

        Assert.Equal(expected, shuffled.Order(NaturalPathComparer.Instance));
    }

    [Fact]
    public void Gives_equal_looking_names_a_stable_order() =>
        Assert.NotEqual(0, NaturalPathComparer.Instance.Compare("page1.png", "page01.png"));
}
