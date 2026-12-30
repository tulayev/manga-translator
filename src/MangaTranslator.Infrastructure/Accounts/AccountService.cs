using System.Net.Mail;
using System.Security.Claims;
using MangaTranslator.Application.Accounts;
using MangaTranslator.Application.Common;
using MangaTranslator.Application.Storage;
using MangaTranslator.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace MangaTranslator.Infrastructure.Accounts;

public sealed class AccountService(
    UserManager<ApplicationUser> users,
    IUserClaimsPrincipalFactory<ApplicationUser> principals,
    MangaTranslatorDbContext database,
    TimeProvider timeProvider) : IAccountService
{
    public const int MinPasswordLength = 10;
    public const int MaxPasswordLength = 128;
    public const int MaxEmailLength = 254;

    // Verified for unknown emails, so that response time does not reveal which accounts exist.
    private static readonly string DecoyHash = new PasswordHasher<ApplicationUser>()
        .HashPassword(new ApplicationUser(), Guid.NewGuid().ToString());

    public async Task<ClaimsPrincipal> RegisterAsync(
        string? email, string? password, CancellationToken cancellationToken)
    {
        var address = (email ?? string.Empty).Trim();
        if (address.Length > MaxEmailLength
            || !MailAddress.TryCreate(address, out var parsed)
            || parsed.Address != address)
        {
            throw new RequestFailedException(FailureKind.Invalid, "Enter a valid email address.", "email");
        }

        CheckNewPassword(password, "password");
        var user = new ApplicationUser { Id = Guid.NewGuid(), UserName = address, Email = address };

        try
        {
            var result = await users.CreateAsync(user, password!);
            if (result.Errors.Any(error => error.Code is
                nameof(IdentityErrorDescriber.DuplicateEmail) or nameof(IdentityErrorDescriber.DuplicateUserName)))
            {
                throw EmailTaken();
            }

            EnsureSucceeded(result);
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // Two registrations with the same email arrived at the same moment.
            throw EmailTaken();
        }

        return await principals.CreateAsync(user);
    }

    public async Task<ClaimsPrincipal> LogInAsync(
        string? email, string? password, CancellationToken cancellationToken)
    {
        var givenPassword = password is { Length: <= MaxPasswordLength } ? password : string.Empty;
        var user = await users.FindByEmailAsync((email ?? string.Empty).Trim());

        if (user is null)
        {
            users.PasswordHasher.VerifyHashedPassword(new ApplicationUser(), DecoyHash, givenPassword);
            throw WrongCredentials();
        }

        // The password is always checked, so that a locked account answers as slowly as an open one.
        var isCorrect = await users.CheckPasswordAsync(user, givenPassword);
        if (await users.IsLockedOutAsync(user))
        {
            throw WrongCredentials();
        }

        if (!isCorrect)
        {
            EnsureSucceeded(await users.AccessFailedAsync(user));
            throw WrongCredentials();
        }

        EnsureSucceeded(await users.ResetAccessFailedCountAsync(user));
        return await principals.CreateAsync(user);
    }

    public async Task<ClaimsPrincipal> ChangePasswordAsync(
        Guid userId, string? currentPassword, string? newPassword, CancellationToken cancellationToken)
    {
        var user = await FindAsync(userId);
        await CheckCurrentPasswordAsync(user, currentPassword, "currentPassword");
        CheckNewPassword(newPassword, "newPassword");

        // This also renews the security stamp, which ends all other logins.
        EnsureSucceeded(await users.ChangePasswordAsync(user, currentPassword!, newPassword!));
        return await principals.CreateAsync(user);
    }

    public async Task DeleteAsync(Guid userId, string? password, CancellationToken cancellationToken)
    {
        var user = await FindAsync(userId);
        await CheckCurrentPasswordAsync(user, password, "password");

        await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);
        var projectIds = await database.Projects
            .Where(project => project.OwnerId == userId)
            .Select(project => project.Id)
            .ToListAsync(cancellationToken);
        database.PendingDeletions.AddRange(projectIds.Select(projectId => new PendingDeletionRecord
        {
            Folder = StorageKeys.ProjectFolder(projectId),
            NotBefore = timeProvider.GetUtcNow(),
        }));

        // The database deletes the user's projects together with the user.
        EnsureSucceeded(await users.DeleteAsync(user));
        await transaction.CommitAsync(cancellationToken);
    }

    private async Task<ApplicationUser> FindAsync(Guid userId) =>
        await users.FindByIdAsync(userId.ToString()) ?? throw WrongCredentials();

    private async Task CheckCurrentPasswordAsync(ApplicationUser user, string? password, string field)
    {
        if (password is not { Length: > 0 and <= MaxPasswordLength }
            || !await users.CheckPasswordAsync(user, password))
        {
            throw new RequestFailedException(FailureKind.Invalid, "The current password is wrong.", field);
        }
    }

    private static void CheckNewPassword(string? password, string field)
    {
        if (password is null || password.Length < MinPasswordLength)
        {
            throw new RequestFailedException(
                FailureKind.Invalid, $"The password must have at least {MinPasswordLength} characters.", field);
        }

        if (password.Length > MaxPasswordLength)
        {
            throw new RequestFailedException(
                FailureKind.Invalid, $"The password can have at most {MaxPasswordLength} characters.", field);
        }
    }

    private static void EnsureSucceeded(IdentityResult result)
    {
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                $"The account operation failed: {string.Join(", ", result.Errors.Select(error => error.Code))}.");
        }
    }

    private static RequestFailedException EmailTaken() =>
        new(FailureKind.Conflict, "An account with this email already exists.", "email");

    private static RequestFailedException WrongCredentials() =>
        new(FailureKind.WrongCredentials, "The email or password is wrong.");
}
