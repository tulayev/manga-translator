using MangaTranslator.Domain.Projects;

namespace MangaTranslator.Application.Projects;

/// <summary>Explains import problems to the user.</summary>
public static class ImportMessages
{
    private const long Megabyte = 1024 * 1024;

    public static string For(ImportFailureReason reason, UploadLimits limits) => reason switch
    {
        ImportFailureReason.PasswordProtected => "The file is protected by a password.",
        ImportFailureReason.DamagedFile => "The file is damaged or incomplete.",
        ImportFailureReason.TooManyPages => $"The upload has more than {limits.MaxPages} pages.",
        ImportFailureReason.TooManyArchiveEntries =>
            $"The archive contains more than {limits.MaxArchiveEntries} files.",
        ImportFailureReason.UnpackedSizeTooLarge =>
            $"The archive unpacks to more than {limits.MaxUnpackedBytes / Megabyte} MB"
            + $" or more than {limits.MaxCompressionRatio} times its own size.",
        ImportFailureReason.NoUsablePages => "The upload contains no usable page.",
        ImportFailureReason.StorageFull => "There is not enough storage space.",
        ImportFailureReason.InterruptedTooOften => "The import was interrupted too many times.",
        _ => "The import failed unexpectedly.",
    };

    public static string For(SkipReason reason, UploadLimits limits) => reason switch
    {
        SkipReason.NotAnImage => "Not a PNG, JPEG or WebP image.",
        SkipReason.TypeMismatch => "The file extension does not match the content.",
        SkipReason.DamagedImage => "The image is damaged.",
        SkipReason.FileTooLarge => $"The image is larger than {limits.MaxImageBytes / Megabyte} MB.",
        SkipReason.TooManyPixels =>
            $"The image has more than {limits.MaxImagePixels / 1_000_000} megapixels"
            + $" or a side longer than {limits.MaxImageSide} pixels.",
        SkipReason.TooSmall => $"The image has a side shorter than {limits.MinImageSide} pixels.",
        SkipReason.Animated => "Animated images are not supported.",
        SkipReason.NestedArchive => "Archives inside an archive are not opened.",
        _ => "The file could not be used.",
    };
}
