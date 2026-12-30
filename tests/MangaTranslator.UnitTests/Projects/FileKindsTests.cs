using MangaTranslator.Application.Projects;
using MangaTranslator.Domain.Projects;
using MangaTranslator.Tests.Shared;

namespace MangaTranslator.UnitTests.Projects;

[Trait("Requirement", "FR-002-07")]
public sealed class FileKindsTests
{
    public static TheoryData<byte[], FileKind> RealFiles => new()
    {
        { TestFiles.Png(), FileKind.Png },
        { TestFiles.Jpeg(), FileKind.Jpeg },
        { TestFiles.WebP(), FileKind.WebP },
        { TestFiles.Zip(("a.png", TestFiles.Png())), FileKind.Zip },
        { TestFiles.Rar(("a.png", TestFiles.Png())), FileKind.Rar },
        { TestFiles.Pdf(1), FileKind.Pdf },
    };

    [Theory]
    [MemberData(nameof(RealFiles))]
    public void Recognises_supported_content(byte[] content, FileKind expected) =>
        Assert.Equal(expected, FileKinds.FromContent(content));

    [Theory]
    [InlineData("")]
    [InlineData("hello world, this is text")]
    [InlineData("RIFF1234WAVE")]
    public void Does_not_recognise_other_content(string content) =>
        Assert.Null(FileKinds.FromContent(System.Text.Encoding.ASCII.GetBytes(content)));

    [Theory]
    [InlineData("application/zip", true)]
    [InlineData("application/octet-stream", true)]
    [InlineData(null, true)]
    [InlineData("image/png", false)]
    public void Accepts_a_declared_type_that_agrees_or_says_nothing(string? mediaType, bool expected) =>
        Assert.Equal(expected, FileKinds.AgreesWithDeclaredType(FileKind.Zip, mediaType));
}
