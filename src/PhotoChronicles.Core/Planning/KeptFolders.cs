using PhotoChronicles.Core.Calendar;
using PhotoChronicles.Core.Scanning;

namespace PhotoChronicles.Core.Planning;

/// <summary>Folders the user wants to keep whole. The closest one above a file counts.</summary>
public static class KeptFolders
{
    public static string? Find(string filePath, string sourceRoot, IReadOnlyCollection<string> keptFolders) =>
        keptFolders
            .Where(folder => PathRules.IsUnder(filePath, folder)
                && (PathRules.Comparer.Equals(folder, sourceRoot) || PathRules.IsUnder(folder, sourceRoot)))
            .MaxBy(folder => folder.Length);

    /// <summary>
    /// Returns the target of every kept folder, for example "2026/03/2026-03-08-Portlaoise-bowling/".
    /// The day comes from the folder name, or from the oldest file inside. Folders without any date are left out.
    /// </summary>
    public static IReadOnlyDictionary<string, string> FindTargets(IEnumerable<PlanInput> files) =>
        files
            .Where(file => file.KeptFolder is not null)
            .GroupBy(file => file.KeptFolder!, PathRules.Comparer)
            .Select(group => (Folder: group.Key, Day: FindDay(group.Key, group)))
            .Where(item => item.Day is not null)
            .ToDictionary(
                item => item.Folder,
                item => FormattableString.Invariant($"{item.Day:yyyy}/{item.Day:MM}/{EventNaming.FolderText(Path.GetFileName(item.Folder))}/"),
                PathRules.Comparer);

    /// <summary>Returns subfolders between the kept folder and the file, with a slash at the end.</summary>
    public static string RelativeFolder(PlanInput file)
    {
        var relative = Path.GetRelativePath(file.KeptFolder!, Path.GetDirectoryName(file.Path)!);
        return relative == "."
            ? string.Empty
            : string.Concat(relative.Split(Path.DirectorySeparatorChar).Select(part => EventNaming.FolderText(part) + "/"));
    }

    private static DateOnly? FindDay(string folder, IEnumerable<PlanInput> files) =>
        FolderNameParser.Parse(Path.GetFileName(folder)).FirstDay
        ?? (files.Min(file => file.Date) is { } oldest ? DateOnly.FromDateTime(oldest) : null);
}
