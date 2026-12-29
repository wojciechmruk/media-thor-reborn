using PhotoChronicles.Core.Folders;

namespace PhotoChronicles.Core.Abstractions;

public interface IFolderChecker
{
    /// <summary>Returns the first problem found, or null when the folder can be used in this role.</summary>
    /// <param name="otherPath">The folder in the other role; empty when not chosen yet.</param>
    FolderProblem? Check(FolderRole role, string path, string otherPath);
}
