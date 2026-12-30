using MangaTranslator.Application.Projects;
using MangaTranslator.Domain.Projects;
using MangaTranslator.Infrastructure.Imports;
using MangaTranslator.Tests.Shared;

namespace MangaTranslator.UnitTests.Imports;

[Trait("Requirement", "FR-002-08")]
public sealed class SkiaImageInspectorTests
{
    private readonly SkiaImageInspector _inspector = new(
        new UploadLimits { MaxImagePixels = 60_000, MaxImageSide = 400, MinImageSide = 100 });

    [Fact]
    public void Returns_the_size_of_a_usable_image()
    {
        var inspection = _inspector.Inspect(TestFiles.WebP(120, 160));

        Assert.Null(inspection.Problem);
        Assert.Equal((120, 160), (inspection.Width, inspection.Height));
    }

    [Fact]
    public void Swaps_the_sides_of_an_image_stored_sideways()
    {
        var inspection = _inspector.Inspect(TestFiles.RotatedJpeg(120, 160));

        Assert.Equal((160, 120), (inspection.Width, inspection.Height));
    }

    [Theory]
    [InlineData(300, 300, SkipReason.TooManyPixels)]
    [InlineData(100, 401, SkipReason.TooManyPixels)]
    [InlineData(99, 200, SkipReason.TooSmall)]
    public void Rejects_sizes_outside_the_limits(int width, int height, SkipReason expected) =>
        Assert.Equal(expected, _inspector.Inspect(TestFiles.Png(width, height)).Problem);

    [Fact]
    public void Rejects_a_truncated_image() =>
        Assert.Equal(SkipReason.DamagedImage, _inspector.Inspect(TestFiles.DamagedPng()).Problem);
}
