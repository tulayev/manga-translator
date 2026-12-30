namespace MangaTranslator.Domain.Projects;

public enum ImportFailureReason
{
    PasswordProtected,
    DamagedFile,
    TooManyPages,
    TooManyArchiveEntries,
    UnpackedSizeTooLarge,
    NoUsablePages,
    StorageFull,
    InterruptedTooOften,
    Unexpected,
}
