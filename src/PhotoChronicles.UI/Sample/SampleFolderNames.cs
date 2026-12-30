using PhotoChronicles.Core.Abstractions;

namespace PhotoChronicles.UI.Sample;

/// <summary>Changes are not saved.</summary>
public sealed class SampleFolderNames : IFolderNameRepository
{
    public Task<IReadOnlyDictionary<string, string>> GetAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyDictionary<string, string>>(new Dictionary<string, string>());

    public Task<IReadOnlyCollection<string>> GetKeptAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyCollection<string>>([]);

    public Task SetKeptAsync(string folder, bool isKept, CancellationToken cancellationToken = default) =>
        Task.CompletedTask;

    public Task SetAsync(string folder, string? name, CancellationToken cancellationToken = default) =>
        Task.CompletedTask;
}
