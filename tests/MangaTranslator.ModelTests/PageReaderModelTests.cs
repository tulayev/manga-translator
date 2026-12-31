using MangaTranslator.Application.Imaging;
using MangaTranslator.Application.Reading;
using MangaTranslator.Domain.Projects;
using MangaTranslator.Infrastructure.Configuration;
using MangaTranslator.Infrastructure.Reading;
using MangaTranslator.Tests.Shared;
using Microsoft.Extensions.Options;

namespace MangaTranslator.ModelTests;

/// <summary>Runs the downloaded detection and OCR models. Requires scripts/setup-models.ps1.</summary>
public sealed class PageReaderModelTests(LocalModels models) : IClassFixture<LocalModels>
{
    [Fact]
    [Trait("Requirement", "FR-003-01")]
    [Trait("Requirement", "FR-003-02")]
    [Trait("Requirement", "FR-003-06")]
    public void Finds_and_reads_separate_dialogue_in_and_outside_bubbles()
    {
        using var drawing = new DrawnPage(900, 1200);
        var bubble = new PixelBox(500, 640, 320, 240);
        drawing.Artwork(40, 700, 440, 1160).Artwork(480, 60, 860, 560).Bubble(bubble);
        drawing.Text(bubble.CenterX, bubble.CenterY, 44, "WAIT...!");
        drawing.Text(230, 160, 38, "DON'T BE", "AFRAID, MARK!");
        drawing.Text(230, 480, 38, "THINK HAPPY", "THOUGHTS!");

        var (language, blocks) = Read(drawing.ToPage());

        Assert.Equal(Language.English, language);
        Assert.Equal(
            ["DON'T BE AFRAID, MARK!", "THINK HAPPY THOUGHTS!", "WAIT...!"], blocks.Select(block => block.SourceText));
        Assert.All(blocks, block => Assert.False(block.NeedsReview));
        Assert.All(blocks, block => Assert.NotEmpty(block.Fragments));
    }

    [SkippableJapaneseFact]
    [Trait("Requirement", "FR-003-03")]
    public void Reads_vertical_japanese_with_the_right_column_first()
    {
        using var drawing = new DrawnPage(900, 1200);
        var bubble = new PixelBox(480, 100, 300, 460);
        drawing.Artwork(40, 620, 860, 1160).Artwork(40, 40, 420, 560).Bubble(bubble)
            .VerticalText((float)bubble.CenterX, 190, 46, "お前はもう", "死んでいる");

        var (language, blocks) = Read(drawing.ToPage());

        Assert.Equal(Language.Japanese, language);
        Assert.Equal("お前はもう死んでいる", Assert.Single(blocks).SourceText);
    }

    [Fact]
    [Trait("Requirement", "FR-003-10")]
    public void Finds_nothing_on_a_page_without_text()
    {
        using var drawing = new DrawnPage(900, 1200);
        drawing.Artwork(40, 40, 860, 560).Artwork(40, 620, 860, 1160);

        Assert.Empty(models.Reader.Read(drawing.ToPage(), null, CancellationToken.None).Regions);
    }

    [Fact]
    [Trait("Requirement", "FR-003-13")]
    public void Reads_the_same_text_after_the_models_were_released()
    {
        using var drawing = new DrawnPage(900, 1200);
        drawing.Artwork(40, 620, 860, 1160);
        drawing.Text(450, 300, 44, "DON'T BE", "AFRAID, MARK!");
        var page = drawing.ToPage();
        var before = Read(page).Blocks.Select(block => (block.SourceText, block.Box, block.ReadingConfidence)).ToList();

        models.Reader.ReleaseModels();

        Assert.NotEmpty(before);
        Assert.Equal(before, Read(page).Blocks.Select(block => (block.SourceText, block.Box, block.ReadingConfidence)));
    }

    private (Language? Language, IReadOnlyList<TextBlock> Blocks) Read(PageImage page)
    {
        var reading = models.Reader.Read(page, null, CancellationToken.None);
        var language = SourceLanguageDetector.Detect(reading.Texts).Language;
        return (language, models.Reader.CreateBlocks(
            page, reading, language ?? Language.English, CancellationToken.None));
    }
}

/// <summary>Skips on computers without a Japanese font, because the page cannot be drawn there.</summary>
public sealed class SkippableJapaneseFactAttribute : FactAttribute
{
    public SkippableJapaneseFactAttribute()
    {
        if (DrawnPage.JapaneseFont is null)
        {
            Skip = "No Japanese font is installed.";
        }
    }
}

/// <summary>Loads the models once for all tests.</summary>
public sealed class LocalModels : IDisposable
{
    private readonly ComicTextRegionDetector _detector;
    private readonly GeneralTextReader _generalReader;
    private readonly JapaneseTextReader _japaneseReader;

    public LocalModels()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "models", "manifest.json")))
        {
            folder = folder.Parent;
        }

        var options = Options.Create(new ModelFileOptions
        {
            RootPath = Path.Combine(folder?.FullName ?? throw new DirectoryNotFoundException("models"), "models"),
        });
        (_detector, _generalReader, _japaneseReader) = (new(options), new(options), new(options));
        Reader = new PageReader(_detector, new LocalOcrService(_generalReader, _japaneseReader), new ReadingLimits());
    }

    public PageReader Reader { get; }

    public void Dispose()
    {
        _detector.Dispose();
        _generalReader.Dispose();
        _japaneseReader.Dispose();
    }
}
