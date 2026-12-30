namespace MangaTranslator.Application.Common;

public enum FailureKind
{
    Invalid,
    WrongCredentials,
    NotFound,
    Conflict,
    TooLarge,
    UnsupportedType,
}

/// <summary>A request that cannot be fulfilled for a reason the user should see.</summary>
public sealed class RequestFailedException(FailureKind kind, string message, string? field = null)
    : Exception(message)
{
    public FailureKind Kind { get; } = kind;

    /// <summary>The input field at fault, when there is one.</summary>
    public string? Field { get; } = field;

    public static RequestFailedException NotFound() =>
        new(FailureKind.NotFound, "The requested item was not found.");
}
