using MangaTranslator.Application.Imports;
using MangaTranslator.Application.Projects;
using MangaTranslator.Domain.Projects;
using MangaTranslator.Infrastructure.Imports;
using MangaTranslator.Tests.Shared;

namespace MangaTranslator.UnitTests.Imports;

public sealed class UploadReaderTests
{
    [Theory]
    [InlineData(FileKind.Zip)]
    [InlineData(FileKind.Rar)]
    [Trait("Requirement", "FR-002-02")]
    public async Task Archive_pages_keep_their_exact_bytes(FileKind kind)
    {
        var first = TestFiles.Png();
        var second = TestFiles.Jpeg();
        (string, byte[])[] entries = [("folder/page1.png", first), ("folder/page2.jpg", second)];
        var archive = kind == FileKind.Zip ? TestFiles.Zip(entries) : TestFiles.Rar(entries);

        var pages = await ReadAllAsync(new ArchiveUploadReader(new UploadLimits()), kind, archive);

        Assert.Equal(["folder/page1.png", "folder/page2.jpg"], pages.Select(page => page.Name));
        Assert.Equal(first, pages[0].Content);
        Assert.Equal(second, pages[1].Content);
    }

    [Fact]
    [Trait("Requirement", "FR-002-10")]
    public async Task System_files_are_ignored_and_other_files_are_reported()
    {
        var archive = TestFiles.Zip(
            ("page.png", TestFiles.Png()),
            ("notes.txt", "text"u8.ToArray()),
            ("extra.cbz", TestFiles.Zip()),
            ("__MACOSX/._page.png", [1]),
            (".hidden/page.png", [1]),
            ("Thumbs.db", [1]));

        var pages = await ReadAllAsync(new ArchiveUploadReader(new UploadLimits()), FileKind.Zip, archive);

        Assert.Equal(
            [("page.png", null), ("notes.txt", SkipReason.NotAnImage), ("extra.cbz", SkipReason.NestedArchive)],
            pages.Select(page => (page.Name, page.SkipReason)));
    }

    [Fact]
    [Trait("Requirement", "FR-002-08")]
    public async Task Unpacking_stops_at_the_compression_limit()
    {
        var bomb = TestFiles.Zip(("page.png", new byte[5_000_000]));

        var failure = await Assert.ThrowsAsync<ImportFailedException>(
            () => ReadAllAsync(new ArchiveUploadReader(new UploadLimits()), FileKind.Zip, bomb));

        Assert.Equal(ImportFailureReason.UnpackedSizeTooLarge, failure.Reason);
    }

    [Fact]
    [Trait("Requirement", "FR-002-08")]
    public async Task Unpacking_stops_at_the_total_size_limit()
    {
        var archive = TestFiles.Zip(("1.png", TestFiles.Png()), ("2.png", TestFiles.Png()));
        var limits = new UploadLimits { MaxUnpackedBytes = TestFiles.Png().Length + 10 };

        var failure = await Assert.ThrowsAsync<ImportFailedException>(
            () => ReadAllAsync(new ArchiveUploadReader(limits), FileKind.Zip, archive));

        Assert.Equal(ImportFailureReason.UnpackedSizeTooLarge, failure.Reason);
    }

    [Fact]
    [Trait("Requirement", "FR-002-08")]
    public async Task An_archive_with_too_many_entries_fails()
    {
        var archive = TestFiles.Zip(("1.txt", []), ("2.txt", []), ("3.txt", []));

        var failure = await Assert.ThrowsAsync<ImportFailedException>(() => ReadAllAsync(
            new ArchiveUploadReader(new UploadLimits { MaxArchiveEntries = 2 }), FileKind.Zip, archive));

        Assert.Equal(ImportFailureReason.TooManyArchiveEntries, failure.Reason);
    }

    [Fact]
    [Trait("Requirement", "FR-002-11")]
    public async Task Protected_and_damaged_archives_fail_with_their_own_reason()
    {
        var reader = new ArchiveUploadReader(new UploadLimits());

        var encrypted = await Assert.ThrowsAsync<ImportFailedException>(
            () => ReadAllAsync(reader, FileKind.Zip, TestFiles.EncryptedZip()));
        var damaged = await Assert.ThrowsAsync<ImportFailedException>(
            () => ReadAllAsync(reader, FileKind.Zip, [.. "PK\u0003\u0004"u8, .. new byte[50]]));

        Assert.Equal(ImportFailureReason.PasswordProtected, encrypted.Reason);
        Assert.Equal(ImportFailureReason.DamagedFile, damaged.Reason);
    }

    [Fact]
    [Trait("Requirement", "FR-002-03")]
    [Trait("Requirement", "FR-002-14")]
    public async Task Pdf_pages_become_lossless_images_in_order()
    {
        var pages = await ReadAllAsync(new PdfUploadReader(new UploadLimits()), FileKind.Pdf, TestFiles.Pdf(3));

        Assert.Equal(["page-001.png", "page-002.png", "page-003.png"], pages.Select(page => page.Name));
        Assert.All(pages, page => Assert.Equal(FileKind.Png, FileKinds.FromContent(page.Content)));
        var inspection = new SkiaImageInspector(new UploadLimits()).Inspect(pages[0].Content);
        Assert.Equal((1800, 2400), (inspection.Width, inspection.Height));
    }

    [Fact]
    [Trait("Requirement", "FR-002-08")]
    public async Task A_pdf_with_too_many_pages_fails()
    {
        var failure = await Assert.ThrowsAsync<ImportFailedException>(() => ReadAllAsync(
            new PdfUploadReader(new UploadLimits { MaxPages = 2 }), FileKind.Pdf, TestFiles.Pdf(3)));

        Assert.Equal(ImportFailureReason.TooManyPages, failure.Reason);
    }

    [Fact]
    [Trait("Requirement", "FR-002-11")]
    public async Task A_damaged_pdf_fails()
    {
        var failure = await Assert.ThrowsAsync<ImportFailedException>(() => ReadAllAsync(
            new PdfUploadReader(new UploadLimits()), FileKind.Pdf, "%PDF-1.7 nothing"u8.ToArray()));

        Assert.Equal(ImportFailureReason.DamagedFile, failure.Reason);
    }

    private static async Task<List<(string Name, byte[] Content, SkipReason? SkipReason)>> ReadAllAsync(
        IUploadReader reader, FileKind kind, byte[] upload)
    {
        var pages = new List<(string, byte[], SkipReason?)>();
        var file = new UploadedFile(0, "upload", kind, "key");
        using var content = new MemoryStream(upload);
        await foreach (var page in reader.ReadAsync(file, content, CancellationToken.None))
        {
            using var copy = new MemoryStream();
            if (page.Content is not null)
            {
                await page.Content.CopyToAsync(copy);
            }

            pages.Add((page.OriginalName, copy.ToArray(), page.SkipReason));
        }

        return pages;
    }
}
