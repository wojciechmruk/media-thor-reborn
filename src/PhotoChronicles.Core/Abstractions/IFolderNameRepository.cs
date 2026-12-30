namespace PhotoChronicles.Core.Abstractions;

/// <summary>Decisions of the user about source folders: their event names and which of them stay as they are.</summary>
public interface IFolderNameRepository
{
    Task<IReadOnlyDictionary<string, string>> GetAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<string>> GetKeptAsync(CancellationToken cancellationToken = default);

    /// <summary>A kept folder goes to the target whole, with its name and subfolders.</summary>
    Task SetKeptAsync(string folder, bool isKept, CancellationToken cancellationToken = default);

    /// <param name="name">Empty for no name at all; null to return to the automatic one.</param>
    Task SetAsync(string folder, string? name, CancellationToken cancellationToken = default);
}
