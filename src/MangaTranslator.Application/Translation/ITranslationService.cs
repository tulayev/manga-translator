using MangaTranslator.Domain.Projects;

namespace MangaTranslator.Application.Translation;

/// <param name="Context">The other texts of the page in reading order, as background only.</param>
/// <param name="Attempt">Starts at 1. A later attempt must be able to give a different answer.</param>
public sealed record TranslationRequest(
    string Text, Language Source, Language Target, IReadOnlyList<string> Context, int Attempt);

/// <summary>Asks a translation model for one text. The answer is unchecked.</summary>
public interface ITranslationService
{
    /// <exception cref="TranslationUnavailableException">The model cannot be used at the moment.</exception>
    Task<string> TranslateAsync(TranslationRequest request, CancellationToken cancellationToken);
}

/// <summary>The translation model cannot be used, so the page cannot be finished now.</summary>
public sealed class TranslationUnavailableException(string message, Exception? innerException = null)
    : Exception(message, innerException);
