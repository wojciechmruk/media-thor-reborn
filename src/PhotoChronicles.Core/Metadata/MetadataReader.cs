using MetadataExtractor;
using PhotoChronicles.Core.Abstractions;
using PhotoChronicles.Core.Metadata.Video;
using PhotoChronicles.Core.Scanning;
using MetadataDirectory = MetadataExtractor.Directory;

namespace PhotoChronicles.Core.Metadata;

/// <summary>Collects dates from all sources, chooses the best one and adds position, size and device.</summary>
public sealed class MetadataReader(IEnumerable<IDateSource> dateSources, TimeProvider timeProvider) : IMetadataReader
{
    private readonly IReadOnlyList<IDateSource> _dateSources = dateSources.ToList();

    public MediaMetadata Read(DiscoveredFile file)
    {
        var content = ReadContent(file);
        var dates = _dateSources
            .SelectMany(source => source.Find(content))
            .DistinctBy(candidate => candidate.Source)
            .ToList();
        var size = EmbeddedDetails.Size(content.Directories);

        return new MediaMetadata(
            dates,
            DateSelector.Select(dates, timeProvider.GetLocalNow().DateTime),
            EmbeddedDetails.Position(content.Directories) ?? content.GoPro?.Position ?? content.SidecarPosition,
            size?.Width,
            size?.Height,
            EmbeddedDetails.Make(content.Directories) ?? (content.GoPro?.Model is null ? null : "GoPro"),
            EmbeddedDetails.Model(content.Directories) ?? content.GoPro?.Model);
    }

    private static MediaContent ReadContent(DiscoveredFile file)
    {
        // Opening is outside of the damage handling: an unreachable file is an error to retry, not missing metadata.
        using var stream = File.OpenRead(file.Path);

        var directories = IgnoreDamage<IReadOnlyList<MetadataDirectory>>(() => ImageMetadataReader.ReadMetadata(stream));
        var content = new MediaContent(file, directories ?? []);
        if (file.Kind != ScannedFileKind.Video)
        {
            return content;
        }

        var tracks = IgnoreDamage(() => Mp4Reader.ReadTracks(stream)) ?? [];
        return content with
        {
            GoProLocalTime = IgnoreDamage(() => GoProTimecodeReader.Read(stream, tracks)),
            GoPro = IgnoreDamage(() => GoProTelemetryReader.Read(stream, tracks)),
            SidecarPosition = IgnoreDamage(() => SubtitlePositionReader.Read(file.Path)),
        };
    }

    // Parsers fail in many ways on damaged or unsupported files; dates from the name and disk still count.
    private static T? IgnoreDamage<T>(Func<T> read)
    {
        try
        {
            return read();
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            return default;
        }
    }
}
