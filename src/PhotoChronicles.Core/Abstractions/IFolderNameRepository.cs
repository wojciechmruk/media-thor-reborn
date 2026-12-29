namespace PhotoChronicles.Core.Abstractions;

/// <summary>Event names entered by the user for source folders.</summary>
public interface IFolderNameRepository
{
    Task<IReadOnlyDictionary<string, string>> GetAsync(CancellationToken cancellationToken = default);

    /// <param name="name">Empty for no name at all; null to return to the automatic one.</param>
    Task SetAsync(string folder, string? name, CancellationToken cancellationToken = default);
}
