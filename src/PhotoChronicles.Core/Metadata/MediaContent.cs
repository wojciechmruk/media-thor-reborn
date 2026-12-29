using PhotoChronicles.Core.Scanning;
using MetadataDirectory = MetadataExtractor.Directory;

namespace PhotoChronicles.Core.Metadata;

/// <summary>A file with the metadata directories found inside; the list is empty when nothing could be read.</summary>
public sealed record MediaContent(DiscoveredFile File, IReadOnlyList<MetadataDirectory> Directories)
{
    /// <summary>Local recording time stored by GoPro cameras next to the UTC one.</summary>
    public TimeOnly? GoProLocalTime { get; init; }
}
