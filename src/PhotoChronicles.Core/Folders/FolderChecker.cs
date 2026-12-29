using PhotoChronicles.Core.Abstractions;
using PhotoChronicles.Core.Scanning;

namespace PhotoChronicles.Core.Folders;

public sealed class FolderChecker : IFolderChecker
{
    public FolderProblem? Check(FolderRole role, string path, string otherPath)
    {
        if (!Path.IsPathFullyQualified(path))
        {
            return FolderProblem.NotAbsolute;
        }

        if (!Directory.Exists(path))
        {
            return FolderProblem.NotFound;
        }

        if (!IsReadable(path))
        {
            return FolderProblem.NotReadable;
        }

        if (role == FolderRole.Target && !IsWritable(path))
        {
            return FolderProblem.NotWritable;
        }

        return Path.IsPathFullyQualified(otherPath) && Overlap(PathRules.Normalize(path), PathRules.Normalize(otherPath))
            ? FolderProblem.Overlapping
            : null;
    }

    private static bool Overlap(string first, string second) =>
        PathRules.Comparer.Equals(first, second)
        || PathRules.IsUnder(first, second)
        || PathRules.IsUnder(second, first);

    private static bool IsReadable(string path) =>
        Succeeds(() => _ = Directory.EnumerateFileSystemEntries(path).Any());

    // Permissions alone do not tell about read-only disks and network shares, so a real file is created and removed.
    private static bool IsWritable(string path) => Succeeds(() =>
    {
        var probe = Path.Combine(path, $".photochronicles-{Guid.NewGuid():N}.tmp");
        using var stream = new FileStream(
            probe, FileMode.CreateNew, FileAccess.Write, FileShare.None, bufferSize: 1, FileOptions.DeleteOnClose);
    });

    private static bool Succeeds(Action action)
    {
        try
        {
            action();
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
