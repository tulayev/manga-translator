namespace MangaTranslator.Application.Projects;

/// <summary>Prepares names supplied by users for display. They are never used as storage paths.</summary>
public static class FileNames
{
    public const int MaxLength = 255;

    public static string ForDisplay(string? name)
    {
        var printable = new string([.. (name ?? string.Empty).Where(character => !char.IsControl(character))]).Trim();

        // The end of a long path identifies the file better than its beginning.
        return printable.Length <= MaxLength ? printable : printable[^MaxLength..];
    }

    public static string WithoutFolder(string name) => name[(name.LastIndexOfAny(['/', '\\']) + 1)..];
}
