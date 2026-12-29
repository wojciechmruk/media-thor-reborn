using System.Globalization;
using System.Text.RegularExpressions;
using MetadataExtractor;
using MetadataExtractor.Formats.Bmp;
using MetadataExtractor.Formats.Exif;
using MetadataExtractor.Formats.Gif;
using MetadataExtractor.Formats.Heif;
using MetadataExtractor.Formats.Jpeg;
using MetadataExtractor.Formats.Png;
using MetadataExtractor.Formats.QuickTime;
using MetadataExtractor.Formats.WebP;
using PhotoChronicles.Core.Models;
using MetadataDirectory = MetadataExtractor.Directory;

namespace PhotoChronicles.Core.Metadata;

/// <summary>Reads position, dimensions and device from metadata directories.</summary>
internal static partial class EmbeddedDetails
{
    public static GeoPoint? Position(IReadOnlyList<MetadataDirectory> directories)
    {
        foreach (var gps in directories.OfType<GpsDirectory>())
        {
            if (gps.TryGetGeoLocation(out var location) && Validate(location.Latitude, location.Longitude) is { } point)
            {
                return point;
            }
        }

        return directories
            .OfType<QuickTimeMetadataHeaderDirectory>()
            .Select(directory => ParseIso6709(directory.GetString(QuickTimeMetadataHeaderDirectory.TagGpsLocation)))
            .FirstOrDefault(point => point is not null);
    }

    /// <summary>Real picture size first; EXIF values may be outdated after resizing.</summary>
    public static (int Width, int Height)? Size(IReadOnlyList<MetadataDirectory> directories)
    {
        foreach (var directory in directories)
        {
            var size = directory switch
            {
                JpegDirectory => Pair(directory, JpegDirectory.TagImageWidth, JpegDirectory.TagImageHeight),
                PngDirectory => Pair(directory, PngDirectory.TagImageWidth, PngDirectory.TagImageHeight),
                QuickTimeTrackHeaderDirectory => Pair(
                    directory, QuickTimeTrackHeaderDirectory.TagWidth, QuickTimeTrackHeaderDirectory.TagHeight),
                HeicImagePropertiesDirectory => Pair(
                    directory, HeicImagePropertiesDirectory.TagImageWidth, HeicImagePropertiesDirectory.TagImageHeight),
                WebPDirectory => Pair(directory, WebPDirectory.TagImageWidth, WebPDirectory.TagImageHeight),
                GifHeaderDirectory => Pair(directory, GifHeaderDirectory.TagImageWidth, GifHeaderDirectory.TagImageHeight),
                BmpHeaderDirectory => Pair(directory, BmpHeaderDirectory.TagImageWidth, BmpHeaderDirectory.TagImageHeight),
                _ => null,
            };
            if (size is not null)
            {
                return size;
            }
        }

        return directories
            .OfType<ExifSubIfdDirectory>()
            .Select(exif => Pair(exif, ExifDirectoryBase.TagExifImageWidth, ExifDirectoryBase.TagExifImageHeight))
            .FirstOrDefault(size => size is not null);
    }

    public static string? Make(IReadOnlyList<MetadataDirectory> directories) =>
        Text(directories, ExifDirectoryBase.TagMake);

    public static string? Model(IReadOnlyList<MetadataDirectory> directories) =>
        Text(directories, ExifDirectoryBase.TagModel);

    private static string? Text(IReadOnlyList<MetadataDirectory> directories, int tag) =>
        directories
            .OfType<ExifIfd0Directory>()
            .Select(directory => directory.GetString(tag)?.Trim('\0', ' '))
            .FirstOrDefault(text => !string.IsNullOrEmpty(text));

    private static (int Width, int Height)? Pair(MetadataDirectory directory, int widthTag, int heightTag) =>
        directory.TryGetInt32(widthTag, out var width) && directory.TryGetInt32(heightTag, out var height)
        && width > 0 && height > 0
            ? (width, height)
            : null;

    private static GeoPoint? ParseIso6709(string? text)
    {
        var match = Iso6709Pattern().Match(text ?? "");
        return match.Success
            ? Validate(Number(match.Groups["latitude"]), Number(match.Groups["longitude"]))
            : null;

        static double Number(Group group) => double.Parse(group.Value, CultureInfo.InvariantCulture);
    }

    // Devices without a signal write 0,0, a point in the Atlantic.
    private static GeoPoint? Validate(double latitude, double longitude) =>
        Math.Abs(latitude) <= 90 && Math.Abs(longitude) <= 180 && (latitude, longitude) != (0, 0)
            ? new GeoPoint(latitude, longitude)
            : null;

    [GeneratedRegex(@"^(?<latitude>[+-][0-9]{1,2}(\.[0-9]+)?)(?<longitude>[+-][0-9]{1,3}(\.[0-9]+)?)(?![0-9.])")]
    private static partial Regex Iso6709Pattern();
}
