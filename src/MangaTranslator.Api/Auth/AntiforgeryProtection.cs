using Microsoft.AspNetCore.Antiforgery;

namespace MangaTranslator.Api.Auth;

/// <summary>
/// Refuses data-changing API requests without a valid antiforgery token.
/// The token names match what Angular uses by default.
/// </summary>
public static class AntiforgeryProtection
{
    public const string HeaderName = "X-XSRF-TOKEN";
    public const string ReadableCookieName = "XSRF-TOKEN";

    public static IApplicationBuilder UseApiAntiforgery(this IApplicationBuilder app) =>
        app.Use(async (context, next) =>
        {
            var request = context.Request;
            if (!ChangesData(request.Method) || !request.Path.StartsWithSegments("/api"))
            {
                await next(context);
                return;
            }

            // Without the header, validation would read the whole upload while searching the form for a token.
            var isValid = request.Headers.ContainsKey(HeaderName)
                && await context.RequestServices.GetRequiredService<IAntiforgery>().IsRequestValidAsync(context);
            if (isValid)
            {
                await next(context);
                return;
            }

            await Results.Problem(
                statusCode: StatusCodes.Status400BadRequest,
                detail: "The antiforgery token is missing or no longer valid. Request a new one and try again.")
                .ExecuteAsync(context);
        });

    /// <summary>Issues a token for the current user. It must be renewed after every login or logout.</summary>
    public static void IssueToken(this IAntiforgery antiforgery, HttpContext context) =>
        context.Response.Cookies.Append(
            ReadableCookieName,
            antiforgery.GetAndStoreTokens(context).RequestToken!,
            new CookieOptions
            {
                HttpOnly = false,
                Secure = context.Request.IsHttps,
                SameSite = SameSiteMode.Lax,
                IsEssential = true,
            });

    private static bool ChangesData(string method) =>
        !HttpMethods.IsGet(method) && !HttpMethods.IsHead(method)
        && !HttpMethods.IsOptions(method) && !HttpMethods.IsTrace(method);
}
