namespace PhotoChronicles.TestMedia;

/// <summary>A synthetic media file together with the metadata a correct reader should report.</summary>
/// <param name="RelativePath">Path below the media folder, with '/' separators.</param>
/// <param name="FileDate">Modification date as the local computer shows it, so results do not depend on its time zone.</param>
public sealed record TestMediaCase(
    string RelativePath,
    string Description,
    byte[] Content,
    DateTime FileDate,
    ExpectedMetadata Expected);

/// <param name="Date">Local time at the place where the file was taken.</param>
/// <param name="Source">One of <see cref="DateSources"/>.</param>
public sealed record ExpectedMetadata(
    DateTime Date,
    string Source,
    double? Latitude = null,
    double? Longitude = null,
    string? Make = null,
    string? Model = null);

/// <summary>Source names, identical to those stored in the file_dates table.</summary>
public static class DateSources
{
    public const string ExifOriginal = "exif_original";
    public const string ExifDigitized = "exif_digitized";
    public const string VideoCreated = "video_created";
    public const string FileName = "file_name";
    public const string FolderName = "folder_name";
    public const string FileModified = "fs_modified";
}
