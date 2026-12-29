using PhotoChronicles.Core.Metadata;
using PhotoChronicles.Core.Scanning;

namespace PhotoChronicles.Core.Abstractions;

public interface IMetadataReader
{
    /// <summary>Reads metadata of a photo or video. Damaged content is not an error, it only yields less data.</summary>
    /// <exception cref="IOException">The file cannot be opened.</exception>
    /// <exception cref="UnauthorizedAccessException">Access to the file is denied.</exception>
    MediaMetadata Read(DiscoveredFile file);
}
