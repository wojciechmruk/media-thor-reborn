using MetadataExtractor;
using MetadataExtractor.Formats.Exif;
using PhotoChronicles.Core.Abstractions;

namespace PhotoChronicles.Core.Metadata.Sources;

/// <summary>EXIF dates are already in local time, so the stored zone is not needed.</summary>
public sealed class ExifDateSource : IDateSource
{
    private static readonly (int Tag, DateSource Source)[] Tags =
    [
        (ExifDirectoryBase.TagDateTimeOriginal, DateSource.ExifOriginal),
        (ExifDirectoryBase.TagDateTimeDigitized, DateSource.ExifDigitized),
        (ExifDirectoryBase.TagDateTime, DateSource.ExifModified),
    ];

    public IEnumerable<DateCandidate> Find(MediaContent content)
    {
        var directories = content.Directories
            .Where(directory => directory is ExifIfd0Directory or ExifSubIfdDirectory)
            .ToList();

        foreach (var (tag, source) in Tags)
        {
            foreach (var directory in directories)
            {
                if (directory.TryGetDateTime(tag, out var value))
                {
                    yield return new DateCandidate(source, DateTime.SpecifyKind(value, DateTimeKind.Unspecified));
                    break;
                }
            }
        }
    }
}
