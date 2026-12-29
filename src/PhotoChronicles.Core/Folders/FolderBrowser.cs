using PhotoChronicles.Core.Abstractions;
using PhotoChronicles.Core.Scanning;

namespace PhotoChronicles.Core.Folders;

public sealed record FolderLink(string Name, string Path);

/// <param name="Trail">Folders from the root down to the opened one.</param>
/// <param name="MediaCount">Photos and videos directly in the folder.</param>
/// <param name="IsReadable">False when the system refused to list the folder.</param>
public sealed record FolderListing(
    string Path, IReadOnlyList<FolderLink> Trail, IReadOnlyList<FolderLink> Folders, int MediaCount, bool IsReadable);

public sealed class FolderBrowser : IFolderBrowser
{
    // Places where Linux desktops mount external disks and network shares.
    private static readonly string[] LinuxMountRoots =
        ["/media/" + Environment.UserName, "/run/media/" + Environment.UserName, "/mnt"];

    public IReadOnlyList<FolderLink> GetShortcuts()
    {
        var personal = new[] { Environment.SpecialFolder.UserProfile, Environment.SpecialFolder.MyPictures, Environment.SpecialFolder.MyVideos }
            .Select(Environment.GetFolderPath)
            .Where(Directory.Exists);
        var disks = OperatingSystem.IsWindows()
            ? DriveInfo.GetDrives().Select(drive => drive.Name)
            : LinuxMountRoots.Where(Directory.Exists).SelectMany(ListFolders).Prepend("/");

        return personal.Concat(disks).Distinct(PathRules.Comparer).Select(ToLink).ToList();
    }

    public FolderListing Open(string path)
    {
        var folder = FindExisting(path);
        var trail = new List<FolderLink>();
        for (var current = folder; current is not null; current = Path.GetDirectoryName(current))
        {
            trail.Insert(0, ToLink(current));
        }

        try
        {
            var folders = ListFolders(folder).Select(ToLink).ToList();
            var mediaCount = Directory.EnumerateFiles(folder)
                .Count(file => MediaFileRules.Classify(file) is ScannedFileKind.Photo or ScannedFileKind.Video);
            return new FolderListing(folder, trail, folders, mediaCount, IsReadable: true);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return new FolderListing(folder, trail, [], 0, IsReadable: false);
        }
    }

    private static string FindExisting(string path)
    {
        if (Path.IsPathFullyQualified(path))
        {
            for (var folder = PathRules.Normalize(path); folder is not null; folder = Path.GetDirectoryName(folder))
            {
                if (Directory.Exists(folder))
                {
                    return folder;
                }
            }
        }

        return Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
    }

    private static IEnumerable<string> ListFolders(string folder) =>
        new DirectoryInfo(folder)
            .EnumerateDirectories()
            .Where(directory => !directory.Name.StartsWith('.')
                && !directory.Attributes.HasFlag(FileAttributes.Hidden)
                && !MediaFileRules.IsExcluded(directory.Name))
            .OrderBy(directory => directory.Name, StringComparer.CurrentCultureIgnoreCase)
            .Select(directory => directory.FullName);

    private static FolderLink ToLink(string path) =>
        new(Path.GetFileName(path) is { Length: > 0 } name ? name : path, path);
}
