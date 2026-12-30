using System.Text;
using PhotoChronicles.Core.Metadata.Video;
using PhotoChronicles.Core.Models;
using PhotoChronicles.TestMedia.Encoding;

namespace PhotoChronicles.Core.Tests.Metadata;

public sealed class VideoPositionTests : IDisposable
{
    private const string Model = "HERO11 Black";
    private static readonly GeoPoint Lisbon = new(38.7223, -9.1393);

    private readonly TempDirectory _temp = new();

    [Fact]
    public void Read_OlderGpsFormat_ReturnsPositionAndModel() =>
        AssertTelemetry(Model, Lisbon, GoProTelemetryEncoder.Gps5(Model, Lisbon.Latitude, Lisbon.Longitude));

    [Fact]
    public void Read_NewerGpsFormat_ReturnsPositionAndModel() =>
        AssertTelemetry("HERO13 Black", Lisbon, GoProTelemetryEncoder.Gps9("HERO13 Black", Lisbon.Latitude, Lisbon.Longitude));

    [Fact]
    public void Read_SignalFoundLater_SkipsStalePositions() =>
        AssertTelemetry(Model, Lisbon,
            GoProTelemetryEncoder.Gps5(Model, 52.2304, 21.0020, fix: 0),
            GoProTelemetryEncoder.Gps5(Model, 52.2304, 21.0020, dilution: 9999),
            GoProTelemetryEncoder.Gps9(Model, 52.2304, 21.0020, fix: 0),
            GoProTelemetryEncoder.Gps5(Model, Lisbon.Latitude, Lisbon.Longitude));

    [Fact]
    public void Read_GpsSwitchedOff_ReturnsOnlyModel() =>
        AssertTelemetry(Model, null, GoProTelemetryEncoder.WithoutGps(Model));

    [Theory]
    [InlineData("Hero6 Black", "HERO6 Black")]
    [InlineData("Camera", null)]
    public void Read_ModelName_MatchesTheOneInPhotos(string written, string? expected) =>
        AssertTelemetry(expected, null, GoProTelemetryEncoder.WithoutGps(written));

    [Fact]
    public void Read_VideoWithoutTelemetry_ReturnsNull()
    {
        using var stream = new MemoryStream(Mp4Encoder.Encode("phone", null));

        Assert.Null(GoProTelemetryReader.Read(stream, Mp4Reader.ReadTracks(stream)));
    }

    [Theory]
    [InlineData("DJI_0001.SRT", "[latitude: 38.7223] [longitude: -9.1393] [altitude: 10.0]")]
    [InlineData("DJI_0001.srt", "[latitude : 38.7223] [longtitude : -9.1393]")]
    public void Read_DroneSubtitles_ReturnsFirstRealPosition(string name, string line)
    {
        _temp.Write(name, Encoding.UTF8.GetBytes($"1\n[latitude: 0.0000] [longitude: 0.0000]\n\n2\n{line}\n"));

        Assert.Equal(Lisbon, SubtitlePositionReader.Read(Path.Combine(_temp.Root, "DJI_0001.MP4")));
    }

    [Fact]
    public void Read_NoSubtitles_ReturnsNull() =>
        Assert.Null(SubtitlePositionReader.Read(Path.Combine(_temp.Root, "DJI_0001.MP4")));

    public void Dispose() => _temp.Dispose();

    private static void AssertTelemetry(string? model, GeoPoint? position, params byte[][] payloads)
    {
        using var stream = new MemoryStream(Mp4Encoder.EncodeGoProTelemetry("gopro", new DateTime(2025, 7, 28), payloads));

        var actual = GoProTelemetryReader.Read(stream, Mp4Reader.ReadTracks(stream));

        Assert.NotNull(actual);
        Assert.Equal(model, actual.Model);
        Assert.Equal(position?.ToString(), actual.Position?.ToString());
    }
}
