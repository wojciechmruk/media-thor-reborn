using PhotoChronicles.Core.Folders;

namespace PhotoChronicles.Core.Abstractions;

/// <summary>Lists folders for the built-in "browse" window. Never changes anything on disk.</summary>
public interface IFolderBrowser
{
    /// <summary>Home, pictures, and disks.</summary>
    IReadOnlyList<FolderLink> GetShortcuts();

    /// <summary>Opens the folder, or the closest existing one above it; the home folder when there is none.</summary>
    FolderListing Open(string path);
}
