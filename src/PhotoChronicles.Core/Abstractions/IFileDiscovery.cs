using PhotoChronicles.Core.Scanning;

namespace PhotoChronicles.Core.Abstractions;

public interface IFileDiscovery
{
    /// <summary>
    /// Lists media files under the root. Unreadable subfolders and files are reported in the result;
    /// only an unreadable root throws.
    /// </summary>
    DiscoveryResult Discover(string root, CancellationToken cancellationToken = default);
}
