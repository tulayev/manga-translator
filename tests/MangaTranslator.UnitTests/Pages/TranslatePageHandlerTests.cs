using MangaTranslator.Application.Imaging;
using MangaTranslator.Application.Lettering;
using MangaTranslator.Application.Pages;
using MangaTranslator.Application.Reading;
using MangaTranslator.Application.Translation;
using MangaTranslator.Domain.Projects;
using MangaTranslator.Infrastructure.Lettering;
using MangaTranslator.Tests.Shared;
using Microsoft.Extensions.Logging.Abstractions;

namespace MangaTranslator.UnitTests.Pages;

public sealed class TranslatePageHandlerTests : IDisposable
{
    private readonly SkiaTranslatedTextRenderer _renderer = new();

    [Fact]
    public async Task Recognises_the_language_and_replaces_the_text()
    {
        using var drawing = new DrawnPage(400, 200);
        var text = drawing.Text(200, 100, 30, "DON'T YOU WANT IT?");
        var page = drawing.ToPage();

        var result = await HandleAsync(page, "DON'T YOU WANT IT?", text, _ => Task.FromResult("Не хочешь?"));

        Assert.Equal(Language.English, result.Source);
        Assert.Equal("Не хочешь?", Assert.Single(result.Blocks).Block.Translation);
        Assert.NotEqual(page.Pixels, result.Image.Pixels);
    }

    [Fact]
    [Trait("Requirement", "FR-004-09")]
    public async Task Produces_nothing_when_the_translation_model_is_unavailable()
    {
        using var drawing = new DrawnPage(400, 200);
        var text = drawing.Text(200, 100, 30, "HELLO THERE");

        await Assert.ThrowsAsync<TranslationUnavailableException>(() => HandleAsync(
            drawing.ToPage(), "HELLO THERE", text, _ => throw new TranslationUnavailableException("not running")));
    }

    [Fact]
    [Trait("Requirement", "FR-003-10")]
    public async Task A_page_without_text_is_returned_unchanged()
    {
        using var drawing = new DrawnPage(300, 200);
        var page = drawing.Artwork(0, 0, 300, 200).ToPage();

        var result = await HandleAsync(page, string.Empty, null, _ => throw new InvalidOperationException("Not needed."));

        Assert.Empty(result.Blocks);
        Assert.Null(result.Source);
        Assert.Equal(page.Pixels, result.Image.Pixels);
    }

    [Fact]
    [Trait("Requirement", "FR-003-13")]
    public async Task Releases_the_reading_models_before_translating()
    {
        using var drawing = new DrawnPage(400, 200);
        var recognition = new FakeRecognition("HELLO THERE", drawing.Text(200, 100, 30, "HELLO THERE"));
        var releasesBeforeTranslation = 0;

        await HandleAsync(drawing.ToPage(), recognition, _ =>
        {
            releasesBeforeTranslation = recognition.Releases;
            return Task.FromResult("Привет");
        });

        Assert.Equal(2, releasesBeforeTranslation); // The detector and the OCR, both played by the same fake.
    }

    public void Dispose() => _renderer.Dispose();

    private Task<TranslatedPage> HandleAsync(
        PageImage page, string source, PixelBox? area, Func<TranslationRequest, Task<string>> translate) =>
        HandleAsync(page, new FakeRecognition(source, area), translate);

    private Task<TranslatedPage> HandleAsync(
        PageImage page, FakeRecognition recognition, Func<TranslationRequest, Task<string>> translate)
    {
        var handler = new TranslatePageHandler(
            new PageReader(recognition, recognition, new ReadingLimits()),
            new BlockTranslator(new FakeModel(translate), NullLogger<BlockTranslator>.Instance),
            new PageLetterer(new OpenCvImageCleanupService(), _renderer, new LetteringLimits()),
            NullLogger<TranslatePageHandler>.Instance);
        return handler.HandleAsync(page, null, Language.Russian, CancellationToken.None);
    }

    private sealed class FakeRecognition(string text, PixelBox? area) : ITextRegionDetector, IOcrService
    {
        public int Releases { get; private set; }

        public IReadOnlyList<TextRegion> Detect(PageImage page, CancellationToken cancellationToken) =>
            area is { } box ? [new TextRegion(TextRegionKind.Free, box, 1, null)] : [];

        public OcrReading Read(
            PageImage page, IReadOnlyList<PixelBox> regions, Language? language, CancellationToken cancellationToken) =>
            new([.. regions.Select(region => new[] { new OcrFragment(text, 1, region, false) })], language);

        public void ReleaseModels() => Releases++;
    }

    private sealed class FakeModel(Func<TranslationRequest, Task<string>> translate) : ITranslationService
    {
        public Task<string> TranslateAsync(TranslationRequest request, CancellationToken cancellationToken) =>
            translate(request);
    }
}
