using PhotoChronicles.Core.Metadata.Video;
using PhotoChronicles.Core.Models;
using PhotoChronicles.Core.Scanning;
using MetadataDirectory = MetadataExtractor.Directory;

namespace PhotoChronicles.Core.Metadata;

/// <summary>A file with the metadata directories found inside; the list is empty when nothing could be read.</summary>
public sealed record MediaContent(DiscoveredFile File, IReadOnlyList<MetadataDirectory> Directories)
{
    /// <summary>Local recording time stored by GoPro cameras next to the UTC one.</summary>
    public TimeOnly? GoProLocalTime { get; init; }

    public GoProTelemetry? GoPro { get; init; }

    /// <summary>Position from a file saved by the camera next to the video.</summary>
    public GeoPoint? SidecarPosition { get; init; }
}
