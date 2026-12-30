using MetadataExtractor;
using MetadataExtractor.Formats.Exif;
using MetadataExtractor.Formats.QuickTime;
using PhotoChronicles.TestMedia;

namespace PhotoChronicles.Core.Tests.TestMedia;

/// <summary>Checks the generated files with an independent reader, so later tests can rely on them.</summary>
public sealed class TestMediaTests : IDisposable
{
    private readonly TempDirectory _temp = new();

    public static TheoryData<string> ExifPaths => PathsWhere(item => item.Expected.Source == DateSources.ExifOriginal);

    // MetadataExtractor, used here as an independent check, does not read the GoPro telemetry track.
    public static TheoryData<string> PositionPaths => PathsWhere(item =>
        item.Expected.Latitude is not null && !Path.GetFileName(item.RelativePath).StartsWith("GX", StringComparison.Ordinal));

    [Theory]
    [MemberData(nameof(ExifPaths))]
    public void Catalog_ExifFile_ContainsExpectedDateAndDevice(string path)
    {
        var testCase = Find(path);
        var directories = Read(testCase);

        var main = directories.OfType<ExifIfd0Directory>().Single();
        var exif = directories.OfType<ExifSubIfdDirectory>().Single();

        Assert.Equal(testCase.Expected.Date, exif.GetDateTime(ExifDirectoryBase.TagDateTimeOriginal));
        Assert.Equal(testCase.Expected.Make, main.GetString(ExifDirectoryBase.TagMake));
        Assert.Equal(testCase.Expected.Model, main.GetString(ExifDirectoryBase.TagModel));
        Assert.Empty(directories.SelectMany(directory => directory.Errors));
    }

    [Theory]
    [MemberData(nameof(PositionPaths))]
    public void Catalog_FileWithPosition_ContainsExpectedCoordinates(string path)
    {
        var testCase = Find(path);
        var (latitude, longitude) = ReadPosition(Read(testCase));

        Assert.Equal(testCase.Expected.Latitude!.Value, latitude, 0.0001);
        Assert.Equal(testCase.Expected.Longitude!.Value, longitude, 0.0001);
    }

    [Fact]
    public void Catalog_PhoneVideo_StoresCreationDateInUtc()
    {
        var header = Read(Find("time-zone/VID_20250729_002000.mp4")).OfType<QuickTimeMovieHeaderDirectory>().Single();

        Assert.Equal(new DateTime(2025, 7, 28, 22, 20, 10), header.GetDateTime(QuickTimeMovieHeaderDirectory.TagCreated));
    }

    [Fact]
    public void Catalog_OnlyDuplicates_ShareContent()
    {
        var repeated = TestMediaCatalog.All
            .GroupBy(item => Convert.ToHexString(item.Content))
            .Where(group => group.Count() > 1)
            .SelectMany(group => group)
            .Select(item => item.RelativePath);

        Assert.Equal(["duplicates/original.jpg", "duplicates/original (copy).jpg"], repeated);
    }

    [Fact]
    public void WriteAll_EmptyFolder_WritesFilesDatesAndManifest()
    {
        TestMediaWriter.WriteAll(_temp.Root, TestMediaCatalog.All);

        Assert.All(TestMediaCatalog.All, item => Assert.Equal(
            item.FileDate, File.GetLastWriteTime(Path.Combine(_temp.Root, TestMediaWriter.MediaFolder, item.RelativePath))));
        var manifest = File.ReadAllLines(Path.Combine(_temp.Root, TestMediaWriter.ManifestName));
        Assert.Equal(TestMediaCatalog.All.Count + 1, manifest.Length);
    }

    [Fact]
    public void WriteAll_FolderWithFiles_ThrowsAndLeavesThemUntouched()
    {
        var existing = _temp.Write("mine.txt", 1, 2, 3);

        Assert.Throws<IOException>(() => TestMediaWriter.WriteAll(_temp.Root, TestMediaCatalog.All));

        Assert.Equal([existing], System.IO.Directory.GetFileSystemEntries(_temp.Root));
    }

    public void Dispose() => _temp.Dispose();

    private static TheoryData<string> PathsWhere(Func<TestMediaCase, bool> condition) =>
        new(TestMediaCatalog.All.Where(condition).Select(item => item.RelativePath));

    private static TestMediaCase Find(string path) => TestMediaCatalog.All.Single(item => item.RelativePath == path);

    private static IReadOnlyList<MetadataExtractor.Directory> Read(TestMediaCase testCase) =>
        ImageMetadataReader.ReadMetadata(new MemoryStream(testCase.Content));

    private static (double Latitude, double Longitude) ReadPosition(IReadOnlyList<MetadataExtractor.Directory> directories)
    {
        if (directories.OfType<GpsDirectory>().SingleOrDefault() is { } gps && gps.TryGetGeoLocation(out var location))
        {
            return (location.Latitude, location.Longitude);
        }

        var text = directories.OfType<QuickTimeMetadataHeaderDirectory>().Single()
            .GetString(QuickTimeMetadataHeaderDirectory.TagGpsLocation);
        Assert.NotNull(text);
        var separator = text.LastIndexOfAny(['+', '-']);
        return (Parse(text[..separator]), Parse(text[separator..].TrimEnd('/')));
    }

    private static double Parse(string text) => double.Parse(text, System.Globalization.CultureInfo.InvariantCulture);
}
