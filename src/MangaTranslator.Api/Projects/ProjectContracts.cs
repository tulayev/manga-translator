using MangaTranslator.Application.Projects;
using MangaTranslator.Domain.Projects;

namespace MangaTranslator.Api.Projects;

public sealed record CreatedProjectResponse(Guid Id);

public sealed record ProjectListResponse(
    IReadOnlyList<ProjectSummaryResponse> Items, int Page, int PageSize, int TotalCount);

/// <param name="SourceLanguage">A language code, or <c>auto</c> when it is detected.</param>
public sealed record ProjectSummaryResponse(
    Guid Id,
    string Name,
    ProjectStatus Status,
    string TargetLanguage,
    string SourceLanguage,
    int PageCount,
    DateTimeOffset CreatedAt)
{
    public static ProjectSummaryResponse From(ProjectSummary project) => new(
        project.Id,
        project.Name,
        project.Status,
        project.TargetLanguage.ToCode(),
        project.SourceLanguage?.ToCode() ?? CreateProjectHandler.AutomaticSourceLanguage,
        project.PageCount,
        project.CreatedAt);
}

public sealed record ProjectResponse(
    Guid Id,
    string Name,
    ProjectStatus Status,
    string TargetLanguage,
    string SourceLanguage,
    DateTimeOffset CreatedAt,
    ImportFailureResponse? Failure,
    IReadOnlyList<PageResponse> Pages,
    IReadOnlyList<SkippedFileResponse> SkippedFiles)
{
    public static ProjectResponse From(Project project, UploadLimits limits) => new(
        project.Id,
        project.Name,
        project.Status,
        project.TargetLanguage.ToCode(),
        project.SourceLanguage?.ToCode() ?? CreateProjectHandler.AutomaticSourceLanguage,
        project.CreatedAt,
        project.FailureReason is { } reason
            ? new ImportFailureResponse(reason, ImportMessages.For(reason, limits), project.FailureReference)
            : null,
        [.. project.Pages.Select(page => new PageResponse(
            page.Id,
            page.Number,
            page.OriginalName,
            page.Width,
            page.Height,
            $"/api/projects/{project.Id}/pages/{page.Id}/source"))],
        [.. project.SkippedFiles.Select(file => new SkippedFileResponse(
            file.OriginalName, file.Reason, ImportMessages.For(file.Reason, limits)))]);
}

public sealed record ImportFailureResponse(ImportFailureReason Reason, string Message, string? Reference);

public sealed record PageResponse(
    Guid Id, int Number, string OriginalName, int Width, int Height, string SourceImageUrl);

public sealed record SkippedFileResponse(string OriginalName, SkipReason Reason, string Message);
