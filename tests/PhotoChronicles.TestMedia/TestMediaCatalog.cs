using System.Globalization;
using PhotoChronicles.TestMedia.Encoding;

namespace PhotoChronicles.TestMedia;

/// <summary>
/// All synthetic files. Expected dates follow the agreed rule: take the earliest plausible date, then among
/// the dates less than a day away from it choose the most reliable source.
/// </summary>
public static class TestMediaCatalog
{
    private static readonly ExifData Phone = new() { Make = "Xiaomi", Model = "2311DRK48G", Offset = "+02:00" };

    public static IReadOnlyList<TestMediaCase> All { get; } =
    [
        // Ordinary files
        Photo("basic/IMG_20250728_091643.jpg", "Phone photo, all dates agree",
            "2025-07-28 09:16:43", Taken(Phone, "2025:07:28 09:16:43"), "2025-07-28 09:16:43"),
        Photo("basic/holiday.jpeg", "JPEG extension, file copied a year later",
            "2026-08-01 12:00:00", Taken(Phone, "2025:07:28 10:00:00"), "2025-07-28 10:00:00"),
        Photo("basic/DSC_0001.JPG", "Upper case extension, camera without time zone",
            "2025-05-10 17:50:14", Taken(new() { Make = "DJI", Model = "FC3411" }, "2025:05:10 17:50:15"),
            "2025-05-10 17:50:15"),
        Photo("basic/edited.png", "PNG with EXIF in the eXIf chunk",
            "2026-01-05 18:00:00", Taken(Phone, "2025:07:28 11:00:00"), "2025-07-28 11:00:00"),
        Photo("basic/Screenshot_20250730-091500.png", "PNG screenshot without EXIF, date and time in the name",
            "2026-01-05 18:00:00", null, "2025-07-30 09:15:00", DateSources.FileName),

        // Time zones
        Photo("time-zone/after-midnight.jpg", "Taken at 00:30 in Poland, file date shows Irish time on the previous day",
            "2025-07-28 23:30:00", Taken(Phone, "2025:07:29 00:30:00"), "2025-07-29 00:30:00"),
        Video("time-zone/VID_20250729_002000.mp4", "Phone video after midnight, creation field in UTC on the previous day",
            "2025-07-28 23:20:10", "2025-07-28 22:20:10", "2025-07-29 00:20:00", DateSources.FileName),
        Video("time-zone/VID_20250728_123024.mp4", "Phone video, name, file date and UTC field differ by full hours",
            "2025-07-28 11:30:41", "2025-07-28 10:30:41", "2025-07-28 12:30:24", DateSources.FileName),
        Video("time-zone/DJI_0001.MP4", "Drone video, creation field already in local time",
            "2025-03-04 16:31:10", "2025-03-04 17:31:07", "2025-03-04 17:31:07", DateSources.VideoCreated),

        Raw("time-zone/GX010001.MP4", "GoPro video after midnight, UTC field on the previous day and local timecode",
            "2025-07-28 23:30:20",
            Mp4Encoder.EncodeGoPro("gopro", Date("2025-07-28 22:30:10"), new TimeOnly(0, 30, 10)),
            new(Date("2025-07-29 00:30:10"), DateSources.VideoCreated)),

        // Conflicting dates
        Photo("conflict/2025-07-28 dinner.jpg", "Name has only a day, EXIF has the time",
            "2025-07-28 15:12:00", Taken(Phone, "2025:07:28 15:12:00"), "2025-07-28 15:12:00"),
        Photo("conflict/IMG_20190615_140000.jpg", "Name is six years older than EXIF",
            "2025-02-01 10:00:00", Taken(Phone, "2025:02:01 10:00:00"), "2019-06-15 14:00:00", DateSources.FileName),
        Photo("conflict/export_20250201_100000.jpg", "EXIF is six years older than the name",
            "2025-02-01 10:00:00", Taken(Phone, "2019:06:15 14:00:00"), "2019-06-15 14:00:00"),
        Photo("conflict/scan-of-old-print.jpg", "Paper photo from 1998 scanned in 2024",
            "2024-11-02 20:00:00",
            Phone with { Original = "1998:08:15 12:00:00", Digitized = "2024:11:02 20:00:00" }, "1998-08-15 12:00:00"),
        Photo("conflict/only-digitized.jpg", "Original date missing, digitized date present",
            "2026-01-01 08:00:00", Phone with { Digitized = "2025:07:28 13:00:00" },
            "2025-07-28 13:00:00", DateSources.ExifDigitized),

        // Clocks that were reset or never set
        Photo("reset-clock/IMG_20250728_140000.jpg", "Camera clock reset to 1980",
            "2025-07-28 14:00:00", Taken(Phone, "1980:01:01 00:03:00"), "2025-07-28 14:00:00", DateSources.FileName),
        Photo("reset-clock/IMG_20250728_141000.jpg", "EXIF date filled with zeros",
            "2025-07-28 14:10:00", Taken(Phone, "0000:00:00 00:00:00"), "2025-07-28 14:10:00", DateSources.FileName),
        Photo("reset-clock/old-card.jpg", "File date reset to 1980 by the memory card",
            "1980-01-01 00:00:00", Taken(Phone, "2025:07:28 14:20:00"), "2025-07-28 14:20:00"),
        Video("reset-clock/VID_20250728_143000.mp4", "Creation field left at zero, which means 1904",
            "2025-07-28 14:30:05", null, "2025-07-28 14:30:00", DateSources.FileName),

        // Dates outside of the metadata
        Photo("no-metadata/IMG-20250728-WA0003.jpg", "Messenger photo, only a day in the name",
            "2026-03-01 10:00:00", null, "2025-07-28 00:00:00", DateSources.FileName),
        Photo("no-metadata/2024-12-24-Christmas/photo.jpg", "Only the folder name has a date",
            "2026-03-01 10:00:00", null, "2024-12-24 00:00:00", DateSources.FolderName),
        Photo("no-metadata/received_10150512345.jpg", "Number in the name looks like the year 1015",
            "2025-07-28 16:00:00", null, "2025-07-28 16:00:00", DateSources.FileModified),
        Photo("no-metadata/image.png", "Nothing but the file date",
            "2025-07-28 16:10:00", null, "2025-07-28 16:10:00", DateSources.FileModified),

        // GPS
        Photo("gps/north-east.jpg", "Warsaw", "2025-08-01 12:00:00",
            Taken(Phone with { Latitude = 52.2304, Longitude = 21.0020 }, "2025:08:01 12:00:00"), "2025-08-01 12:00:00"),
        Photo("gps/south-west.jpg", "Rio de Janeiro, both coordinates negative", "2025-08-01 12:01:00",
            Taken(Phone with { Latitude = -22.9519, Longitude = -43.2105 }, "2025:08:01 12:01:00"), "2025-08-01 12:01:00"),
        Photo("gps/south-east.png", "Sydney, position in a PNG file", "2025-08-01 12:02:00",
            Taken(Phone with { Latitude = -33.8568, Longitude = 151.2153 }, "2025:08:01 12:02:00"), "2025-08-01 12:02:00"),
        PhotoWithoutPosition("gps/zero.jpg", "Position 0,0 means no signal", "2025-08-01 12:03:00",
            Taken(Phone with { Latitude = 0, Longitude = 0 }, "2025:08:01 12:03:00"), "2025-08-01 12:03:00"),
        PhotoWithoutPosition("gps/latitude-only.jpg", "Longitude missing", "2025-08-01 12:04:00",
            Taken(Phone with { Latitude = 52.2304 }, "2025:08:01 12:04:00"), "2025-08-01 12:04:00"),
        Video("gps/VID_20250801_121223.mp4", "Phone video with a position", "2025-08-01 11:12:31",
            "2025-08-01 10:12:31", "2025-08-01 12:12:23", DateSources.FileName, 52.2304, 21.0020),
        Raw("gps/GX010002_20250801_121300.MP4", "GoPro video with the position only in the telemetry track", "2025-08-01 12:13:20",
            Mp4Encoder.EncodeGoProTelemetry("gopro gps", Date("2025-08-01 10:13:08"),
                GoProTelemetryEncoder.Gps5("HERO11 Black", 0, 0, fix: 0), GoProTelemetryEncoder.Gps5("HERO11 Black", 52.2304, 21.0020)),
            new(Date("2025-08-01 12:13:00"), DateSources.FileName, 52.2304, 21.0020, "GoPro", "HERO11 Black")),

        // Damaged files and duplicates
        Raw("damaged/IMG_20250728_150000.jpg", "EXIF block points outside of the file",
            "2025-07-28 15:00:00", JpegEncoder.Encode("damaged exif", ExifEncoder.EncodeCorrupted()),
            new(Date("2025-07-28 15:00:00"), DateSources.FileName)),
        Raw("damaged/truncated.jpg", "Picture cut in half, EXIF at the beginning is intact",
            "2026-01-01 08:00:00", Truncated(Taken(Phone, "2025:07:28 15:10:00")),
            new(Date("2025-07-28 15:10:00"), DateSources.ExifOriginal, Make: Phone.Make, Model: Phone.Model)),
        Raw("damaged/png-inside.jpg", "PNG saved with a JPG extension",
            "2026-01-01 08:00:00", PngEncoder.Encode("png inside", Exif(Taken(Phone, "2025:07:28 15:20:00"))),
            new(Date("2025-07-28 15:20:00"), DateSources.ExifOriginal, Make: Phone.Make, Model: Phone.Model)),
        Duplicate("duplicates/original.jpg", "First of two identical files"),
        Duplicate("duplicates/original (copy).jpg", "Second of two identical files"),
    ];

    private static ExifData Taken(ExifData device, string date) =>
        device with { Original = date, Digitized = date, Modified = date };

    private static TestMediaCase Photo(string path, string description, string fileDate, ExifData? exif,
        string expectedDate, string expectedSource = DateSources.ExifOriginal)
    {
        var expected = new ExpectedMetadata(
            Date(expectedDate), expectedSource, exif?.Latitude, exif?.Longitude, exif?.Make, exif?.Model);
        var exifBlock = exif is null ? null : Exif(exif);
        var content = path.EndsWith(".png", StringComparison.Ordinal)
            ? PngEncoder.Encode(path, exifBlock)
            : JpegEncoder.Encode(path, exifBlock);
        return Raw(path, description, fileDate, content, expected);
    }

    private static TestMediaCase PhotoWithoutPosition(
        string path, string description, string fileDate, ExifData exif, string expectedDate)
    {
        var photo = Photo(path, description, fileDate, exif, expectedDate);
        return photo with { Expected = photo.Expected with { Latitude = null, Longitude = null } };
    }

    private static TestMediaCase Video(string path, string description, string fileDate, string? created,
        string expectedDate, string expectedSource, double? latitude = null, double? longitude = null) =>
        Raw(path, description, fileDate,
            Mp4Encoder.Encode(path, created is null ? null : Date(created), latitude, longitude),
            new(Date(expectedDate), expectedSource, latitude, longitude));

    private static TestMediaCase Duplicate(string path, string description) =>
        Raw(path, description, "2025-07-28 17:00:00",
            JpegEncoder.Encode("duplicate", Exif(Taken(Phone, "2025:07:28 17:00:00"))),
            new(Date("2025-07-28 17:00:00"), DateSources.ExifOriginal, Make: Phone.Make, Model: Phone.Model));

    private static TestMediaCase Raw(
        string path, string description, string fileDate, byte[] content, ExpectedMetadata expected) =>
        new(path, description, content, Date(fileDate), expected);

    private static byte[] Truncated(ExifData exif)
    {
        var complete = JpegEncoder.Encode("truncated", Exif(exif));
        return complete[..(complete.Length / 2)];
    }

    private static byte[] Exif(ExifData exif) => ExifEncoder.Encode(exif, TestPattern.Width, TestPattern.Height);

    private static DateTime Date(string text) =>
        DateTime.ParseExact(text, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
}
