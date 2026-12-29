using PhotoChronicles.Core.Abstractions;

namespace PhotoChronicles.Core.Metadata.Sources;

/// <summary>Dates kept by the disk, shown in the time zone of this computer.</summary>
public sealed class FileSystemDateSource(TimeProvider timeProvider) : IDateSource
{
    public IEnumerable<DateCandidate> Find(MediaContent content) =>
    [
        new(DateSource.FileCreated, ToLocal(File.GetCreationTimeUtc(content.File.Path))),
        new(DateSource.FileModified, ToLocal(new DateTime(content.File.LastWriteUtcTicks, DateTimeKind.Utc))),
    ];

    private DateTime ToLocal(DateTime utc) =>
        DateTime.SpecifyKind(TimeZoneInfo.ConvertTimeFromUtc(utc, timeProvider.LocalTimeZone), DateTimeKind.Unspecified);
}
