using Microsoft.Extensions.DependencyInjection;
using PhotoChronicles.Core.Abstractions;
using PhotoChronicles.Core.Metadata;
using PhotoChronicles.Core.Models;
using PhotoChronicles.Core.Scanning;
using PhotoChronicles.TestMedia;

namespace PhotoChronicles.Core.Tests.Metadata;

/// <summary>The real reader, composed as in the app, on synthetic files.</summary>
public sealed class MetadataReaderTests : IDisposable
{
    private static readonly Dictionary<DateSource, string> SourceNames = new()
    {
        [DateSource.ExifOriginal] = DateSources.ExifOriginal,
        [DateSource.ExifDigitized] = DateSources.ExifDigitized,
        [DateSource.VideoCreated] = DateSources.VideoCreated,
        [DateSource.FileName] = DateSources.FileName,
        [DateSource.FolderName] = DateSources.FolderName,
        [DateSource.FileModified] = DateSources.FileModified,
    };

    private readonly TempDirectory _temp = new();
    private readonly ServiceProvider _services = new ServiceCollection().AddPhotoChroniclesCore().BuildServiceProvider();

    public static TheoryData<string> AllPaths => new(TestMediaCatalog.All.Select(item => item.RelativePath));

    [Theory]
    [MemberData(nameof(AllPaths))]
    public void Read_SyntheticFile_ReturnsExpectedMetadata(string relativePath)
    {
        var testCase = TestMediaCatalog.All.Single(item => item.RelativePath == relativePath);
        var expected = testCase.Expected;

        var actual = Read(TestMediaWriter.Write(_temp.Root, testCase));

        Assert.NotNull(actual.BestDate);
        Assert.Equal((expected.Date, expected.Source), (actual.BestDate.Value, SourceNames[actual.BestDate.Source]));
        Assert.Equal((expected.Make, expected.Model), (actual.Make, actual.Model));
        Assert.Equal((320, 240), (actual.Width, actual.Height));
        Assert.Equal(Rounded(expected.Latitude, expected.Longitude), Rounded(actual.Position?.Latitude, actual.Position?.Longitude));
    }

    [Fact]
    public void Read_FileThatIsNotMedia_StillReturnsDateFromName()
    {
        var actual = Read(_temp.Write("VID_20250728_091643.mp4", 1, 2, 3));

        Assert.Equal(DateSource.FileName, actual.BestDate?.Source);
        Assert.Null(actual.Position);
    }

    [Fact]
    public void Read_MissingFile_Throws() =>
        Assert.ThrowsAny<IOException>(() => Read(Path.Combine(_temp.Root, "none.jpg")));

    public void Dispose()
    {
        _services.Dispose();
        _temp.Dispose();
    }

    private MediaMetadata Read(string path)
    {
        var info = new FileInfo(path);
        return _services.GetRequiredService<IMetadataReader>().Read(new DiscoveredFile(
            path,
            MediaFileRules.Classify(path) ?? throw new ArgumentException("Not a media file", nameof(path)),
            info.Exists ? info.Length : 0,
            info.LastWriteTimeUtc.Ticks));
    }

    private static (double?, double?) Rounded(double? latitude, double? longitude) =>
        (Round(latitude), Round(longitude));

    private static double? Round(double? value) => value is { } number ? Math.Round(number, 4) : null;
}
