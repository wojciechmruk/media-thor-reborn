using PhotoChronicles.Core.Abstractions;

namespace PhotoChronicles.UI.Sample;

/// <summary>Changes are not saved.</summary>
public sealed class SampleFolderNames : IFolderNameRepository
{
    public Task<IReadOnlyDictionary<string, string>> GetAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyDictionary<string, string>>(new Dictionary<string, string>());

    public Task SetAsync(string folder, string? name, CancellationToken cancellationToken = default) =>
        Task.CompletedTask;
}
