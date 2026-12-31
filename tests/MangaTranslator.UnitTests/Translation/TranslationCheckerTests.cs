using MangaTranslator.Application.Translation;
using MangaTranslator.Domain.Projects;

namespace MangaTranslator.UnitTests.Translation;

[Trait("Requirement", "FR-004-05")]
public sealed class TranslationCheckerTests
{
    [Theory]
    [InlineData("")]
    [InlineData("Sure, here is the translation: Привет!")]
    [InlineData("Перевод: Привет!")]
    [InlineData("Привет!\n\nNote: informal greeting")]
    [InlineData("Hello!")]
    [InlineData("Hola, amigo")]
    [InlineData("Привет 你好")]
    [InlineData("Привет, мой дорогой друг, как же давно мы с тобой не виделись, проходи скорее!")]
    public void Refuses_unusable_answers(string answer) =>
        Assert.Null(TranslationChecker.Accept("Hello!", answer, Language.English, Language.Russian));

    [Theory]
    [InlineData(" Привет! ", "Привет!")]
    [InlineData("\"Привет!\"", "Привет!")]
    [InlineData("Привет,\nДенджи!", "Привет, Денджи!")]
    public void Accepts_and_cleans_usable_answers(string answer, string expected) =>
        Assert.Equal(
            expected, TranslationChecker.Accept("Hello, Denji!", answer, Language.English, Language.Russian));

    [Fact]
    public void Allows_longer_answers_for_compact_scripts() =>
        Assert.NotNull(TranslationChecker.Accept(
            "絶対許さん", "I will never, ever forgive you for this!", Language.Japanese, Language.English));

    [Theory]
    [Trait("Requirement", "FR-004-07")]
    [InlineData("Yo'q, bo‘ldi! O`zim g’alaba qilaman", "Yoʻq, boʻldi! Oʻzim gʻalaba qilaman")]
    [InlineData("Yōq, Ōzim ḡalaba qilaman", "Yoʻq, Oʻzim gʻalaba qilaman")]
    [InlineData("Ma'no va san’at", "Maʼno va sanʼat")]
    [InlineData("U 'xo'p' dedi", "U 'xoʻp' dedi")]
    public void Writes_uzbek_letters_in_one_way(string answer, string expected) =>
        Assert.Equal(expected, TranslationChecker.Accept(
            "He said that is enough and I will win", answer, Language.English, Language.Uzbek));

    [Theory]
    [Trait("Requirement", "FR-004-07")]
    [InlineData("Қўрқма!")]
    [InlineData("Men yetişмайман!")]
    [InlineData("Yūgʻurma, qoʻrqma!")]
    [InlineData("Qoʻrqma!”} id=")]
    [InlineData("```json")]
    [InlineData("Donʼt be afraid!")]
    public void Refuses_uzbek_in_another_alphabet_or_with_leftovers(string answer) =>
        Assert.Null(TranslationChecker.Accept("Don't be afraid!", answer, Language.English, Language.Uzbek));

    [Theory]
    [InlineData("You idiot! Do you have any idea how worried I was?", "Sen, sen, sen, sen, sen, sen, sen,", false)]
    [InlineData("Think happy thoughts! Do it right now!", "Men buni, men buni, men buni, men buni, men buni", false)]
    [InlineData("No, no, no, no, no!", "Yoʻq, yoʻq, yoʻq, yoʻq, yoʻq, yoʻq!", true)]
    [InlineData("Run away from here!", "Qoch, qoch, qoch bu yerdan!", true)]
    public void Refuses_a_stuck_answer_but_not_a_repeated_source(string source, string answer, bool isAccepted) =>
        Assert.Equal(isAccepted, TranslationChecker.Accept(
            source, answer, Language.English, Language.Uzbek) is not null);

    [Theory]
    [InlineData("OK, пошли!", true)]
    [InlineData("Не бoйся, Dенджи!", false)]
    public void Allows_latin_words_but_not_mixed_ones_in_russian(string answer, bool isAccepted) =>
        Assert.Equal(isAccepted, TranslationChecker.Accept(
            "Don't be afraid!", answer, Language.English, Language.Russian) is not null);
}
