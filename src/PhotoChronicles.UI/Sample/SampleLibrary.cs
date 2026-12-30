using PhotoChronicles.Core.Abstractions;
using PhotoChronicles.Core.Scanning;
using PhotoChronicles.Core.Thumbnails;

namespace PhotoChronicles.UI.Sample;

/// <summary>Demo mode has no real files, so scanning, planning and thumbnails do nothing.</summary>
public sealed class SampleLibrary : IFolderScanner, IPlanner, IThumbnailStore
{
    public string? Folder => null;

    public bool SupportsVideo => false;

    public Task<ScanResult> ScanAsync(
        string root, IProgress<ScanProgress>? progress = null, CancellationToken cancellationToken = default) =>
        Task.FromResult(new ScanResult(0, 0, 0, 0, 0, 0, []));

    public Task RebuildAsync(string sourceRoot, string? targetRoot, CancellationToken cancellationToken = default) =>
        Task.CompletedTask;

    public Task<byte[]?> GetAsync(ThumbnailRequest request, CancellationToken cancellationToken = default) =>
        Task.FromResult<byte[]?>(null);

    public Task<int> ClearAsync(CancellationToken cancellationToken = default) => Task.FromResult(0);
}
