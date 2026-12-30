using MangaTranslator.Application.Reading;
using MangaTranslator.Domain.Projects;

namespace MangaTranslator.UnitTests.Reading;

[Trait("Requirement", "FR-003-04")]
public sealed class SourceLanguageDetectorTests
{
    [Theory]
    [InlineData("お前はもう死んでいる", Language.Japanese)]
    [InlineData("I WON'T LET YOU GO THERE ALONE!", Language.English)]
    [InlineData("Я тебя никогда не брошу!", Language.Russian)]
    [InlineData("Men seni hech qachon tashlab ketmayman, do'stim!", Language.Uzbek)]
    [InlineData("나는 너를 절대 떠나지 않을 거야", Language.Korean)]
    [InlineData("我绝对不会离开你的", Language.Chinese)]
    public void Recognises_every_source_language(string text, Language expected) =>
        Assert.Equal(new LanguageGuess(expected, true), SourceLanguageDetector.Detect([text]));

    [Fact]
    [Trait("Requirement", "FR-003-05")]
    public void Is_uncertain_without_words() =>
        Assert.Equal(new LanguageGuess(null, false), SourceLanguageDetector.Detect(["!?", "12"]));

    [Fact]
    [Trait("Requirement", "FR-003-05")]
    public void Is_uncertain_with_very_little_text() =>
        Assert.False(SourceLanguageDetector.Detect(["OK!"]).IsCertain);

    [Fact]
    public void Uses_the_main_language_when_a_project_mixes_two() =>
        Assert.Equal(
            Language.Japanese,
            SourceLanguageDetector.Detect(["STOP!", "そこで何をしているんだ", "早く逃げろ"]).Language);
}
