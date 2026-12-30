using System.Globalization;
using System.Threading.RateLimiting;
using MangaTranslator.Api.Auth;
using Microsoft.AspNetCore.RateLimiting;

namespace MangaTranslator.Api;

public static class RateLimits
{
    public const string Credentials = "credentials";
    public const string Uploads = "uploads";

    private const int PermitsPerMinute = 10;

    public static IServiceCollection AddApiRateLimits(this IServiceCollection services) =>
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = WriteRejectionAsync;
            options.AddPolicy(Credentials, context => PerMinute(
                context.Connection.RemoteIpAddress?.ToString() ?? "unknown"));
            options.AddPolicy(Uploads, context => PerMinute(context.User.GetId().ToString()));
        });

    // A sliding window prevents a double burst around the start of a new minute.
    private static RateLimitPartition<string> PerMinute(string key) =>
        RateLimitPartition.GetSlidingWindowLimiter(key, _ => new SlidingWindowRateLimiterOptions
        {
            PermitLimit = PermitsPerMinute,
            Window = TimeSpan.FromMinutes(1),
            SegmentsPerWindow = 6,
        });

    private static async ValueTask WriteRejectionAsync(OnRejectedContext context, CancellationToken cancellationToken)
    {
        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
        {
            context.HttpContext.Response.Headers.RetryAfter =
                Math.Ceiling(retryAfter.TotalSeconds).ToString(CultureInfo.InvariantCulture);
        }

        await Results.Problem(
            statusCode: StatusCodes.Status429TooManyRequests,
            detail: "Too many attempts. Try again later.")
            .ExecuteAsync(context.HttpContext);
    }
}
