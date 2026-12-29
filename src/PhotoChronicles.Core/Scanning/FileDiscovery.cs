using PhotoChronicles.Core.Abstractions;
using PhotoChronicles.Core.Folders;

namespace PhotoChronicles.Core.Scanning;

public sealed class FileDiscovery : IFileDiscovery
{
    // The defaults would silently skip hidden files and swallow access errors.
    private static readonly EnumerationOptions Options = new()
    {
        AttributesToSkip = 0,
        IgnoreInaccessible = false,
        RecurseSubdirectories = false,
    };

    public DiscoveryResult Discover(string root, CancellationToken cancellationToken = default)
    {
        var files = new List<DiscoveredFile>();
        var unreadableFiles = new List<string>();
        var unreadableDirectories = new List<string>();
        var pending = new Stack<DirectoryInfo>([new DirectoryInfo(root)]);
        var isRoot = true;

        while (pending.TryPop(out var directory))
        {
            var entries = new List<FileSystemInfo>();
            try
            {
                foreach (var entry in directory.EnumerateFileSystemInfos("*", Options))
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    entries.Add(entry);
                }
            }
            catch (Exception exception) when (!isRoot && IsAccessProblem(exception))
            {
                // Entries listed before the failure are still used.
                unreadableDirectories.Add(directory.FullName);
            }

            isRoot = false;
            foreach (var entry in entries.Where(entry => !MediaFileRules.IsExcluded(entry.Name)))
            {
                Visit(entry);
            }
        }

        // Undecodable file names can collapse into the same text; only one of them can be stored.
        return new DiscoveryResult(
            files.DistinctBy(file => file.Path, PathRules.Comparer).ToList(),
            unreadableFiles,
            unreadableDirectories);

        void Visit(FileSystemInfo entry)
        {
            var kind = entry is FileInfo ? MediaFileRules.Classify(entry.Name) : null;
            if (entry is FileInfo && kind is null)
            {
                return;
            }

            try
            {
                // Links could form a loop or list the same photo twice. LinkTarget is used instead of
                // the ReparsePoint attribute, because OneDrive sets that attribute on ordinary files.
                if (entry.LinkTarget is not null)
                {
                    return;
                }

                if (entry is DirectoryInfo subdirectory)
                {
                    if (!WorkFolders.IsWorkFolder(subdirectory.Name))
                    {
                        pending.Push(subdirectory);
                    }
                }
                else if (entry is FileInfo file)
                {
                    files.Add(new DiscoveredFile(file.FullName, kind!.Value, file.Length, file.LastWriteTimeUtc.Ticks));
                }
            }
            catch (Exception exception) when (IsAccessProblem(exception))
            {
                (entry is DirectoryInfo ? unreadableDirectories : unreadableFiles).Add(entry.FullName);
            }
        }
    }

    private static bool IsAccessProblem(Exception exception) =>
        exception is IOException or UnauthorizedAccessException;
}
