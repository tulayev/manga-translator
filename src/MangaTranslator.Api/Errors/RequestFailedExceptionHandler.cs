using MangaTranslator.Application.Common;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace MangaTranslator.Api.Errors;

/// <summary>Turns expected failures into Problem Details. Anything else becomes a plain 500 without details.</summary>
internal sealed class RequestFailedExceptionHandler(IProblemDetailsService problemDetails) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is not RequestFailedException failure)
        {
            return false;
        }

        httpContext.Response.StatusCode = failure.Kind switch
        {
            FailureKind.Invalid => StatusCodes.Status400BadRequest,
            FailureKind.WrongCredentials => StatusCodes.Status401Unauthorized,
            FailureKind.NotFound => StatusCodes.Status404NotFound,
            FailureKind.Conflict => StatusCodes.Status409Conflict,
            FailureKind.TooLarge => StatusCodes.Status413PayloadTooLarge,
            FailureKind.UnsupportedType => StatusCodes.Status415UnsupportedMediaType,
            _ => StatusCodes.Status500InternalServerError,
        };

        var problem = failure.Field is null
            ? new ProblemDetails()
            : new HttpValidationProblemDetails(
                new Dictionary<string, string[]> { [failure.Field] = [failure.Message] });
        problem.Title = null;
        problem.Status = httpContext.Response.StatusCode;
        problem.Detail = failure.Message;

        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problem,
        });
    }
}
