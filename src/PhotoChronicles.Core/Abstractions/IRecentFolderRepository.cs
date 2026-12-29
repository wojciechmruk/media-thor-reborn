using PhotoChronicles.Core.Folders;

namespace PhotoChronicles.Core.Abstractions;

public interface IRecentFolderRepository
{
    /// <summary>Returns recently used folders, newest first.</summary>
    Task<IReadOnlyList<string>> GetAsync(FolderRole role, CancellationToken cancellationToken = default);

    /// <summary>Puts the folder at the top of the list and forgets the oldest ones.</summary>
    Task AddAsync(FolderRole role, string path, CancellationToken cancellationToken = default);
}
