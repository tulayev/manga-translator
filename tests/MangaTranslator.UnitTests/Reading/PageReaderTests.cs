using MangaTranslator.Application.Imaging;
using MangaTranslator.Application.Reading;
using MangaTranslator.Domain.Projects;

namespace MangaTranslator.UnitTests.Reading;

public sealed class PageReaderTests
{
    private static readonly PageImage Page = new(10, 10, new byte[400]);

    [Theory]
    [Trait("Requirement", "FR-003-09")]
    [InlineData(0.9, 0.3, ReviewReason.ReadWithLowConfidence)]
    [InlineData(0.35, 0.9, ReviewReason.FoundWithLowConfidence)]
    public void Marks_doubtful_blocks_with_the_reason(double detection, double reading, ReviewReason expected)
    {
        var block = Assert.Single(Read(detection, new OcrFragment("HELLO", reading, new PixelBox(0, 0, 5, 5), false)));

        Assert.Equal([expected], block.ReviewReasons);
    }

    [Fact]
    [Trait("Requirement", "FR-003-09")]
    public void Marks_a_region_in_which_nothing_could_be_read() =>
        Assert.True(Assert.Single(Read(0.9)).NeedsReview);

    [Fact]
    public void Accepts_a_block_that_was_read_well() =>
        Assert.False(Assert.Single(Read(
            0.9, new OcrFragment("HELLO", 0.9, new PixelBox(0, 0, 5, 5), false))).NeedsReview);

    private static IReadOnlyList<TextBlock> Read(double detectionConfidence, params OcrFragment[] fragments)
    {
        var reader = new PageReader(
            new FakeDetector(detectionConfidence), new FakeOcr(fragments), new ReadingLimits());
        var reading = reader.Read(Page, Language.English, CancellationToken.None);
        return reader.CreateBlocks(Page, reading, Language.English, CancellationToken.None);
    }

    private sealed class FakeDetector(double confidence) : ITextRegionDetector
    {
        public IReadOnlyList<TextRegion> Detect(PageImage page, CancellationToken cancellationToken) =>
            [new TextRegion(TextRegionKind.Free, new PixelBox(0, 0, 5, 5), confidence, null)];

        public void ReleaseModels()
        {
        }
    }

    private sealed class FakeOcr(OcrFragment[] fragments) : IOcrService
    {
        public OcrReading Read(
            PageImage page, IReadOnlyList<PixelBox> regions, Language? language, CancellationToken cancellationToken) =>
            new([fragments], language);

        public void ReleaseModels()
        {
        }
    }
}
