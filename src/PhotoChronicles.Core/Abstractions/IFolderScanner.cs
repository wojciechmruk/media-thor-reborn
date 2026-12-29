using PhotoChronicles.Core.Scanning;

namespace PhotoChronicles.Core.Abstractions;

public interface IFolderScanner
{
    /// <exception cref="DirectoryNotFoundException">The folder does not exist.</exception>
    Task<ScanResult> ScanAsync(
        string root,
        IProgress<ScanProgress>? progress = null,
        CancellationToken cancellationToken = default);
}
