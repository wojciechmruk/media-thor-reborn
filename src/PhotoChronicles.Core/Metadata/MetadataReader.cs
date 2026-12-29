using MetadataExtractor;
using PhotoChronicles.Core.Abstractions;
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
            EmbeddedDetails.Position(content.Directories),
            size?.Width,
            size?.Height,
            EmbeddedDetails.Make(content.Directories),
            EmbeddedDetails.Model(content.Directories));
    }

    private static MediaContent ReadContent(DiscoveredFile file)
    {
        // Opening is outside of the damage handling: an unreachable file is an error to retry, not missing metadata.
        using var stream = File.OpenRead(file.Path);

        var directories = IgnoreDamage<IReadOnlyList<MetadataDirectory>>(() => ImageMetadataReader.ReadMetadata(stream));
        var goProTime = file.Kind == ScannedFileKind.Video
            ? IgnoreDamage<TimeOnly?>(() => GoProTimecodeReader.Read(stream))
            : null;

        return new MediaContent(file, directories ?? []) { GoProLocalTime = goProTime };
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
