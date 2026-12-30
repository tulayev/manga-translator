using System.Security.Claims;
using MangaTranslator.Infrastructure;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;

namespace MangaTranslator.Api.Auth;

public static class AuthenticationSetup
{
    private static readonly TimeSpan LoginLifetime = TimeSpan.FromDays(14);

    /// <summary>Logins elsewhere end within this time after a password change or account deletion.</summary>
    private static readonly TimeSpan LoginRecheckInterval = TimeSpan.FromMinutes(1);

    public static void AddApiAuthentication(this WebApplicationBuilder builder)
    {
        var services = builder.Services;
        services.AddAccounts().AddSignInManager();
        services.AddAuthentication(IdentityConstants.ApplicationScheme)
            .AddIdentityCookies(cookies => cookies.ApplicationCookie!.Configure(options =>
            {
                options.Cookie.Name = "manga-translator";
                options.Cookie.HttpOnly = true;
                options.Cookie.SameSite = SameSiteMode.Lax;
                options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
                options.ExpireTimeSpan = LoginLifetime;
                options.SlidingExpiration = true;
                options.Events.OnRedirectToLogin = context => WriteStatus(context.Response, StatusCodes.Status401Unauthorized);
                options.Events.OnRedirectToAccessDenied = context => WriteStatus(context.Response, StatusCodes.Status403Forbidden);
            }));
        services.Configure<SecurityStampValidatorOptions>(options => options.ValidationInterval = LoginRecheckInterval);
        services.AddAuthorizationBuilder()
            .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());
        services.AddAntiforgery(options => options.HeaderName = AntiforgeryProtection.HeaderName);

        // Without stored keys, every restart would log everyone out.
        var dataProtection = services.AddDataProtection().SetApplicationName("MangaTranslator");
        if (builder.Configuration["DataProtection:KeysPath"] is { Length: > 0 } keysPath)
        {
            dataProtection.PersistKeysToFileSystem(new DirectoryInfo(
                Path.GetFullPath(keysPath, builder.Environment.ContentRootPath)));
        }
    }

    public static Guid GetId(this ClaimsPrincipal user) =>
        Guid.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new InvalidOperationException("The user is not logged in."));

    public static Task SignInAsync(this HttpContext context, ClaimsPrincipal user) =>
        context.SignInAsync(
            IdentityConstants.ApplicationScheme, user, new AuthenticationProperties { IsPersistent = true });

    private static Task WriteStatus(HttpResponse response, int statusCode)
    {
        // The status code page middleware adds the Problem Details body.
        response.StatusCode = statusCode;
        return Task.CompletedTask;
    }
}
