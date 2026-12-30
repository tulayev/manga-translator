using System.Security.Claims;

namespace MangaTranslator.Application.Accounts;

/// <summary>
/// Manages user accounts. Methods that prove who the user is return the identity to sign in with.
/// Failures are reported as <see cref="Common.RequestFailedException"/>.
/// </summary>
public interface IAccountService
{
    Task<ClaimsPrincipal> RegisterAsync(string? email, string? password, CancellationToken cancellationToken);

    /// <summary>Fails in the same way for an unknown email, a wrong password and a locked account.</summary>
    Task<ClaimsPrincipal> LogInAsync(string? email, string? password, CancellationToken cancellationToken);

    /// <summary>Changes the password and ends all other logins.</summary>
    Task<ClaimsPrincipal> ChangePasswordAsync(
        Guid userId, string? currentPassword, string? newPassword, CancellationToken cancellationToken);

    /// <summary>Deletes the account with all its projects and image files.</summary>
    Task DeleteAsync(Guid userId, string? password, CancellationToken cancellationToken);
}
