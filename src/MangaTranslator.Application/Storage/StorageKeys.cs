namespace MangaTranslator.Application.Storage;

/// <summary>Builds storage keys from generated identifiers only, never from names supplied by users.</summary>
public static class StorageKeys
{
    public static string ProjectFolder(Guid projectId) => $"projects/{projectId:N}";

    public static string UploadsFolder(Guid projectId) => $"{ProjectFolder(projectId)}/uploads";

    public static string PagesFolder(Guid projectId) => $"{ProjectFolder(projectId)}/pages";

    public static string NewUpload(Guid projectId) => $"{UploadsFolder(projectId)}/{Guid.NewGuid():N}";

    public static string Page(Guid projectId, int importAttempt, Guid pageId) =>
        $"{PagesFolder(projectId)}/{importAttempt}/{pageId:N}";
}
