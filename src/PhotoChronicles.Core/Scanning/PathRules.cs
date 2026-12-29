namespace PhotoChronicles.Core.Scanning;

/// <summary>Path comparison that follows the file system: case-insensitive on Windows, case-sensitive on Linux.</summary>
public static class PathRules
{
    private static readonly StringComparison Comparison = OperatingSystem.IsWindows()
        ? StringComparison.OrdinalIgnoreCase
        : StringComparison.Ordinal;

    public static StringComparer Comparer { get; } = StringComparer.FromComparison(Comparison);

    public static string Normalize(string path) => Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));

    /// <summary>True for anything inside the directory; "/foto2/a.jpg" is not under "/foto".</summary>
    public static bool IsUnder(string path, string directory)
    {
        var prefix = Path.EndsInDirectorySeparator(directory) ? directory : directory + Path.DirectorySeparatorChar;
        return path.StartsWith(prefix, Comparison);
    }
}
