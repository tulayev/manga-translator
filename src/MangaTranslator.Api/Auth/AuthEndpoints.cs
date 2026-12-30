using System.Security.Claims;
using MangaTranslator.Application.Accounts;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;

namespace MangaTranslator.Api.Auth;

public sealed record CredentialsRequest(string? Email, string? Password);

public sealed record ChangePasswordRequest(string? CurrentPassword, string? NewPassword);

public sealed record DeleteAccountRequest(string? Password);

public sealed record UserResponse(Guid Id, string Email);

public static class AuthEndpoints
{
    public static void MapAuthEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/auth");
        group.MapGet("/antiforgery", GetAntiforgeryToken).AllowAnonymous();
        group.MapPost("/register", RegisterAsync).AllowAnonymous().RequireRateLimiting(RateLimits.Credentials);
        group.MapPost("/login", LogInAsync).AllowAnonymous().RequireRateLimiting(RateLimits.Credentials);
        group.MapPost("/logout", LogOutAsync);
        group.MapGet("/me", (ClaimsPrincipal user) => ToResponse(user));
        group.MapPost("/change-password", ChangePasswordAsync);
        group.MapPost("/delete-account", DeleteAccountAsync);
    }

    private static IResult GetAntiforgeryToken(HttpContext context, IAntiforgery antiforgery)
    {
        antiforgery.IssueToken(context);
        return Results.NoContent();
    }

    private static async Task<IResult> RegisterAsync(
        CredentialsRequest request,
        IAccountService accounts,
        IAntiforgery antiforgery,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        var user = await accounts.RegisterAsync(request.Email, request.Password, cancellationToken);
        await StartSessionAsync(context, antiforgery, user);
        return Results.Created("/api/auth/me", ToResponse(user));
    }

    private static async Task<IResult> LogInAsync(
        CredentialsRequest request,
        IAccountService accounts,
        IAntiforgery antiforgery,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        var user = await accounts.LogInAsync(request.Email, request.Password, cancellationToken);
        await StartSessionAsync(context, antiforgery, user);
        return Results.Ok(ToResponse(user));
    }

    private static async Task<IResult> LogOutAsync(HttpContext context, IAntiforgery antiforgery)
    {
        await EndSessionAsync(context, antiforgery);
        return Results.NoContent();
    }

    private static async Task<IResult> ChangePasswordAsync(
        ChangePasswordRequest request,
        IAccountService accounts,
        IAntiforgery antiforgery,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        var user = await accounts.ChangePasswordAsync(
            context.User.GetId(), request.CurrentPassword, request.NewPassword, cancellationToken);
        await StartSessionAsync(context, antiforgery, user);
        return Results.NoContent();
    }

    private static async Task<IResult> DeleteAccountAsync(
        DeleteAccountRequest request,
        IAccountService accounts,
        IAntiforgery antiforgery,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        await accounts.DeleteAsync(context.User.GetId(), request.Password, cancellationToken);
        await EndSessionAsync(context, antiforgery);
        return Results.NoContent();
    }

    // Antiforgery tokens belong to one user, so a new one is needed whenever the user changes.
    private static async Task StartSessionAsync(HttpContext context, IAntiforgery antiforgery, ClaimsPrincipal user)
    {
        await context.SignInAsync(user);
        context.User = user;
        antiforgery.IssueToken(context);
    }

    private static async Task EndSessionAsync(HttpContext context, IAntiforgery antiforgery)
    {
        await context.SignOutAsync(IdentityConstants.ApplicationScheme);
        context.User = new ClaimsPrincipal(new ClaimsIdentity());
        antiforgery.IssueToken(context);
    }

    private static UserResponse ToResponse(ClaimsPrincipal user) =>
        new(user.GetId(), user.FindFirstValue(ClaimTypes.Email) ?? string.Empty);
}
