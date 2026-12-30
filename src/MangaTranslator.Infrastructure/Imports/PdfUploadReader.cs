using System.Runtime.CompilerServices;
using MangaTranslator.Application.Imports;
using MangaTranslator.Application.Projects;
using MangaTranslator.Domain.Projects;
using PDFtoImage;
using PDFtoImage.Exceptions;
using SkiaSharp;

namespace MangaTranslator.Infrastructure.Imports;

/// <summary>Converts PDF pages to PNG, one at a time.</summary>
public sealed class PdfUploadReader(UploadLimits limits) : IUploadReader
{
    private const int LongSidePixels = 2_400;

    public bool OrdersPagesByName => false;

    public bool CanRead(FileKind kind) => kind == FileKind.Pdf;

    public async IAsyncEnumerable<CandidatePage> ReadAsync(
        UploadedFile file, Stream content, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await Task.CompletedTask;
        var pageCount = Read(() => Conversion.GetPageCount(content, leaveOpen: true));
        if (pageCount > limits.MaxPages)
        {
            throw new ImportFailedException(ImportFailureReason.TooManyPages);
        }

        for (var index = 0; index < pageCount; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var pageIndex = index;
            using var image = Read(() => Convert(content, pageIndex));
            yield return new CandidatePage($"page-{index + 1:000}.png", image);
        }
    }

    private static MemoryStream Convert(Stream content, Index pageIndex)
    {
        var size = Conversion.GetPageSize(content, pageIndex, leaveOpen: true);
        var isWide = size.Width > size.Height;
        var options = new RenderOptions
        {
            Width = isWide ? LongSidePixels : null,
            Height = isWide ? null : LongSidePixels,
            WithAspectRatio = true,
            BackgroundColor = SKColors.White,
        };
        using var bitmap = Conversion.ToImage(content, pageIndex, leaveOpen: true, options: options);
        var image = new MemoryStream();
        bitmap.Encode(image, SKEncodedImageFormat.Png, quality: 100);
        image.Position = 0;
        return image;
    }

    private static T Read<T>(Func<T> read)
    {
        try
        {
            return read();
        }
        catch (Exception exception) when (
            exception is PdfPasswordProtectedException or PdfUnsupportedSecuritySchemeException)
        {
            throw new ImportFailedException(ImportFailureReason.PasswordProtected, exception);
        }
        catch (PdfException exception)
        {
            throw new ImportFailedException(ImportFailureReason.DamagedFile, exception);
        }
    }
}
