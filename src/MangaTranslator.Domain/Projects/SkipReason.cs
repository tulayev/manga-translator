namespace MangaTranslator.Domain.Projects;

public enum SkipReason
{
    NotAnImage,
    TypeMismatch,
    DamagedImage,
    FileTooLarge,
    TooManyPixels,
    TooSmall,
    Animated,
    NestedArchive,
}
