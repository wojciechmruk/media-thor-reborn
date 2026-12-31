using PhotoChronicles.Core.Scanning;

namespace PhotoChronicles.Core.Folders;

/// <summary>
/// Folders created by the app inside the source folder: sorted files and duplicates put aside.
/// They are never treated as new files to sort.
/// </summary>
public static class WorkFolders
{
    public const string SortedName = "_Sorted";
    public const string DuplicatesName = "_Duplicates";

    // Earlier versions put originals here.
    private const string OriginalsName = "_Originals";

    private static readonly HashSet<string> Names =
        new(StringComparer.OrdinalIgnoreCase) { SortedName, DuplicatesName, OriginalsName };

    /// <summary>Target used when the user does not choose another one.</summary>
    public static string DefaultTarget(string sourceRoot) => Path.Combine(sourceRoot, SortedName);

    public static string Duplicates(string sourceRoot) => Path.Combine(sourceRoot, DuplicatesName);

    public static bool IsWorkFolder(string name) => Names.Contains(name);

    /// <summary>True for files under the source folder that are waiting to be sorted.</summary>
    public static bool IsSourceFile(string path, string sourceRoot) =>
        PathRules.IsUnder(path, sourceRoot)
        && !Path.GetRelativePath(sourceRoot, path)
            .Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
            .Any(IsWorkFolder);
}
