using System.Security.Claims;
using MangaTranslator.Api.Auth;
using MangaTranslator.Application.Common;
using MangaTranslator.Application.Projects;
using MangaTranslator.Application.Storage;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Http.Metadata;

namespace MangaTranslator.Api.Projects;

public static class ProjectEndpoints
{
    private const int MaxPageSize = 100;

    // Room for the form fields and part headers around the files themselves.
    private const long FormOverheadBytes = 1024 * 1024;

    public static void MapProjectEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var limits = endpoints.ServiceProvider.GetRequiredService<UploadLimits>();
        var group = endpoints.MapGroup("/api/projects");
        group.MapPost("/", CreateAsync)
            .WithMetadata(new BodySizeLimit(limits.MaxUploadBytes + FormOverheadBytes))
            .RequireRateLimiting(RateLimits.Uploads);
        group.MapGet("/", ListAsync);
        group.MapGet("/{projectId:guid}", GetAsync);
        group.MapDelete("/{projectId:guid}", DeleteAsync);
        group.MapGet("/{projectId:guid}/pages/{pageId:guid}/source", GetSourceImageAsync);
    }

    private static async Task<IResult> CreateAsync(
        HttpRequest request,
        ClaimsPrincipal user,
        CreateProjectHandler handler,
        UploadLimits limits,
        CancellationToken cancellationToken)
    {
        var form = await ReadFormAsync(request, limits, cancellationToken);
        var projectId = await handler.HandleAsync(
            new CreateProjectCommand(
                user.GetId(),
                form["name"],
                form["targetLanguage"],
                form["sourceLanguage"],
                [.. form.Files.Select(file => new IncomingFile(
                    file.FileName, file.ContentType, file.Length, file.OpenReadStream))]),
            cancellationToken);
        return Results.Accepted($"/api/projects/{projectId}", new CreatedProjectResponse(projectId));
    }

    private static async Task<ProjectListResponse> ListAsync(
        ClaimsPrincipal user,
        IProjectRepository projects,
        CancellationToken cancellationToken,
        int page = 1,
        int pageSize = 20)
    {
        if (page is < 1 or > 1_000_000)
        {
            throw new RequestFailedException(FailureKind.Invalid, "The page must be 1 or higher.", "page");
        }

        if (pageSize is < 1 or > MaxPageSize)
        {
            throw new RequestFailedException(
                FailureKind.Invalid, $"The page size must be between 1 and {MaxPageSize}.", "pageSize");
        }

        var (items, totalCount) = await projects.ListAsync(
            user.GetId(), (page - 1) * pageSize, pageSize, cancellationToken);
        return new ProjectListResponse([.. items.Select(ProjectSummaryResponse.From)], page, pageSize, totalCount);
    }

    private static async Task<ProjectResponse> GetAsync(
        Guid projectId,
        ClaimsPrincipal user,
        IProjectRepository projects,
        UploadLimits limits,
        CancellationToken cancellationToken)
    {
        var project = await projects.FindAsync(user.GetId(), projectId, cancellationToken)
            ?? throw RequestFailedException.NotFound();
        return ProjectResponse.From(project, limits);
    }

    private static async Task<IResult> DeleteAsync(
        Guid projectId, ClaimsPrincipal user, IProjectRepository projects, CancellationToken cancellationToken) =>
        await projects.DeleteAsync(user.GetId(), projectId, cancellationToken)
            ? Results.NoContent()
            : throw RequestFailedException.NotFound();

    private static async Task<IResult> GetSourceImageAsync(
        Guid projectId,
        Guid pageId,
        ClaimsPrincipal user,
        IProjectRepository projects,
        IFileStorage storage,
        HttpResponse response,
        CancellationToken cancellationToken)
    {
        var page = await projects.FindPageAsync(user.GetId(), projectId, pageId, cancellationToken)
            ?? throw RequestFailedException.NotFound();

        // A source image never changes, but it is private to its owner.
        response.Headers.CacheControl = "private, max-age=86400, immutable";
        response.Headers.XContentTypeOptions = "nosniff";
        var image = await storage.OpenReadAsync(page.StorageKey, cancellationToken);
        return Results.Stream(image, FileKinds.GetImageMediaType(page.Format));
    }

    private static async Task<IFormCollection> ReadFormAsync(
        HttpRequest request, UploadLimits limits, CancellationToken cancellationToken)
    {
        if (!request.HasFormContentType)
        {
            throw new RequestFailedException(FailureKind.Invalid, "Send the files as a multipart form.", "files");
        }

        try
        {
            return await request.ReadFormAsync(
                new FormOptions { MultipartBodyLengthLimit = limits.MaxUploadBytes }, cancellationToken);
        }
        catch (BadHttpRequestException exception) when (
            exception.StatusCode == StatusCodes.Status413PayloadTooLarge)
        {
            throw UploadTooLarge(limits);
        }
        catch (InvalidDataException) when (request.ContentLength > limits.MaxUploadBytes)
        {
            throw UploadTooLarge(limits);
        }
        catch (InvalidDataException)
        {
            throw new RequestFailedException(FailureKind.Invalid, "The upload could not be read.", "files");
        }
    }

    private static RequestFailedException UploadTooLarge(UploadLimits limits) =>
        new(FailureKind.TooLarge, $"The upload is larger than {limits.MaxUploadBytes / (1024 * 1024)} MB.", "files");

    private sealed record BodySizeLimit(long? MaxRequestBodySize) : IRequestSizeLimitMetadata;
}
