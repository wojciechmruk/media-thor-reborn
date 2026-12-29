using System.Diagnostics;
using PhotoChronicles.Core.Models;
using PhotoChronicles.Core.Thumbnails;
using PhotoChronicles.TestMedia;
using PhotoChronicles.TestMedia.Encoding;
using SkiaSharp;

namespace PhotoChronicles.Media.Tests;

public sealed class ThumbnailStoreTests : IDisposable
{
    private static readonly string Hash = new('a', 64);

    private readonly string _temp = Directory.CreateTempSubdirectory("pc-media-tests-").FullName;
    private readonly ThumbnailStore _store;

    public ThumbnailStoreTests() => _store = new ThumbnailStore(
        Path.Combine(_temp, "thumbnails"), [new PhotoThumbnailGenerator(), new VideoThumbnailGenerator()]);

    [Fact]
    public async Task Get_LargePhoto_IsReducedAndKeepsProportions()
    {
        var path = WritePhoto("big.png", 1600, 800);

        using var thumbnail = await LoadAsync(path, MediaKind.Photo);

        Assert.Equal((320, 160), (thumbnail.Width, thumbnail.Height));
    }

    [Fact]
    public async Task Get_SecondTime_UsesStoredFile()
    {
        var path = WritePhoto("a.png", 400, 400);
        var first = await GetAsync(path, MediaKind.Photo);
        File.Delete(path);

        Assert.Equal(first, await GetAsync(path, MediaKind.Photo));
    }

    [Fact]
    public async Task Get_SidewaysPhoto_IsTurnedUpright()
    {
        // Red at the top of the stored picture; orientation 6 means it must be turned right, so red ends up right.
        var path = Path.Combine(_temp, "sideways.jpg");
        File.WriteAllBytes(path, WithOrientation(EncodeRedOverBlue(400, 200), 6));

        using var thumbnail = await LoadAsync(path, MediaKind.Photo);

        Assert.Equal((160, 320), (thumbnail.Width, thumbnail.Height));
        Assert.True(thumbnail.GetPixel(150, 160) is { Red: > 200, Blue: < 60 });
        Assert.True(thumbnail.GetPixel(10, 160) is { Red: < 60, Blue: > 200 });
    }

    [Theory]
    [InlineData("damaged/IMG_20250728_150000.jpg")]
    [InlineData("damaged/truncated.jpg")]
    [InlineData("damaged/png-inside.jpg")]
    public async Task Get_DamagedPhoto_StillHasThumbnail(string relativePath)
    {
        var path = TestMediaWriter.Write(_temp, TestMediaCatalog.All.Single(item => item.RelativePath == relativePath));

        Assert.NotNull(await GetAsync(path, MediaKind.Photo));
    }

    [Theory]
    [InlineData(MediaKind.Photo)]
    [InlineData(MediaKind.Video)]
    public async Task Get_FileThatIsNotMedia_ReturnsNullAndLeavesNoFiles(MediaKind kind)
    {
        var path = Path.Combine(_temp, "text.bin");
        File.WriteAllText(path, "not a picture");

        Assert.Null(await GetAsync(path, kind));
        Assert.Empty(Directory.EnumerateFiles(_store.Folder, "*", SearchOption.AllDirectories));
    }

    [Fact]
    public async Task Get_Video_ShowsFrameFromTheMiddle()
    {
        // FFmpeg is optional for the app, so it is optional here as well.
        if (!new VideoThumbnailGenerator().IsAvailable)
        {
            return;
        }

        var path = Path.Combine(_temp, "video.mp4");
        using (var ffmpeg = Process.Start("ffmpeg",
            [
                "-v", "error", "-f", "lavfi", "-i", "color=red:size=640x360:rate=10:duration=1",
                "-f", "lavfi", "-i", "color=blue:size=640x360:rate=10:duration=2",
                "-f", "lavfi", "-i", "color=red:size=640x360:rate=10:duration=1",
                "-filter_complex", "concat=n=3", "-pix_fmt", "yuv420p", path,
            ]))
        {
            await ffmpeg.WaitForExitAsync();
        }

        using var thumbnail = await LoadAsync(path, MediaKind.Video);

        Assert.Equal((320, 180), (thumbnail.Width, thumbnail.Height));
        Assert.True(thumbnail.GetPixel(160, 90) is { Blue: > 200, Red: < 60 });
    }

    [Fact]
    public async Task Clear_RemovesOnlyThumbnails()
    {
        await GetAsync(WritePhoto("a.png", 400, 400), MediaKind.Photo);
        var foreign = Path.Combine(_store.Folder, "holiday.jpg");
        File.WriteAllText(foreign, "mine");

        Assert.Equal(1, await _store.ClearAsync());

        Assert.Equal([foreign], Directory.EnumerateFiles(_store.Folder, "*", SearchOption.AllDirectories));
    }

    [Fact]
    public async Task Get_FolderDeletedByUser_IsCreatedAgain()
    {
        var path = WritePhoto("a.png", 400, 400);
        await GetAsync(path, MediaKind.Photo);
        Directory.Delete(_store.Folder, recursive: true);

        Assert.NotNull(await GetAsync(path, MediaKind.Photo));
    }

    public void Dispose() => Directory.Delete(_temp, recursive: true);

    private Task<byte[]?> GetAsync(string path, MediaKind kind) => _store.GetAsync(new ThumbnailRequest(path, Hash, kind));

    private async Task<SKBitmap> LoadAsync(string path, MediaKind kind)
    {
        var bytes = await GetAsync(path, kind);
        Assert.NotNull(bytes);
        return SKBitmap.Decode(bytes);
    }

    private string WritePhoto(string name, int width, int height)
    {
        var path = Path.Combine(_temp, name);
        File.WriteAllBytes(path, Encode(width, height, SKEncodedImageFormat.Png));
        return path;
    }

    private static byte[] EncodeRedOverBlue(int width, int height) => Encode(width, height, SKEncodedImageFormat.Jpeg);

    private static byte[] Encode(int width, int height, SKEncodedImageFormat format)
    {
        using var surface = SKSurface.Create(new SKImageInfo(width, height));
        surface.Canvas.Clear(SKColors.Blue);
        using var red = new SKPaint { Color = SKColors.Red };
        surface.Canvas.DrawRect(0, 0, width, height / 2f, red);
        using var image = surface.Snapshot();
        return image.Encode(format, 95).ToArray();
    }

    private static byte[] WithOrientation(byte[] jpeg, ushort orientation)
    {
        var exif = ExifEncoder.Encode(new ExifData { Orientation = orientation }, 1, 1);
        byte[] payload = [.. "Exif\0\0"u8, .. exif];
        var length = payload.Length + 2;
        return [.. jpeg[..2], 0xFF, 0xE1, (byte)(length >> 8), (byte)length, .. payload, .. jpeg[2..]];
    }
}
