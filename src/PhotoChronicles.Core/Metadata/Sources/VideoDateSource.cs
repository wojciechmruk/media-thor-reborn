using System.Globalization;
using MetadataExtractor;
using MetadataExtractor.Formats.QuickTime;
using PhotoChronicles.Core.Abstractions;

namespace PhotoChronicles.Core.Metadata.Sources;

/// <summary>
/// Converts the creation date of a video to local time. The field is in UTC, so the zone comes from the best
/// available hint: Apple's own local date, GoPro timecode, and finally the zone of this computer.
/// </summary>
public sealed class VideoDateSource(TimeProvider timeProvider) : IDateSource
{
    // DJI drones break the specification and store local time.
    private const string LocalTimePrefix = "DJI_";
    private static readonly TimeSpan OffsetStep = TimeSpan.FromMinutes(15);
    private static readonly TimeSpan OffsetTolerance = TimeSpan.FromMinutes(1);

    public IEnumerable<DateCandidate> Find(MediaContent content)
    {
        if (FindLocalTime(content) is { } value)
        {
            yield return new DateCandidate(DateSource.VideoCreated, DateTime.SpecifyKind(value, DateTimeKind.Unspecified));
        }
    }

    private DateTime? FindLocalTime(MediaContent content)
    {
        var appleDate = content.Directories
            .OfType<QuickTimeMetadataHeaderDirectory>()
            .Select(directory => directory.GetString(QuickTimeMetadataHeaderDirectory.TagCreationDate))
            .FirstOrDefault(text => text is not null);
        if (DateTimeOffset.TryParse(appleDate, CultureInfo.InvariantCulture, DateTimeStyles.None, out var withZone))
        {
            return withZone.DateTime;
        }

        var header = content.Directories.OfType<QuickTimeMovieHeaderDirectory>().FirstOrDefault();
        if (header is null || !header.TryGetDateTime(QuickTimeMovieHeaderDirectory.TagCreated, out var created))
        {
            return null;
        }

        if (Path.GetFileName(content.File.Path).StartsWith(LocalTimePrefix, StringComparison.OrdinalIgnoreCase))
        {
            return created;
        }

        if (content.GoProLocalTime is { } localTime && FindOffset(created, localTime) is { } offset)
        {
            return created + offset;
        }

        var utc = DateTime.SpecifyKind(created, DateTimeKind.Utc);
        return TimeZoneInfo.ConvertTimeFromUtc(utc, timeProvider.LocalTimeZone);
    }

    /// <summary>Zone offset between both clocks, or null when the difference does not look like a time zone.</summary>
    private static TimeSpan? FindOffset(DateTime utc, TimeOnly local)
    {
        var difference = local.ToTimeSpan() - utc.TimeOfDay;
        var offset = OffsetStep * Math.Round(difference / OffsetStep);
        if ((difference - offset).Duration() > OffsetTolerance)
        {
            return null;
        }

        // Real zones range from -12 to +14 hours; anything else crossed midnight.
        return offset < TimeSpan.FromHours(-12) ? offset + TimeSpan.FromDays(1)
            : offset > TimeSpan.FromHours(14) ? offset - TimeSpan.FromDays(1)
            : offset;
    }
}
