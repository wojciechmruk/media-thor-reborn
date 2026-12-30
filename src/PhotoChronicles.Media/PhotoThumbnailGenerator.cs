using PhotoChronicles.Core.Models;
using SkiaSharp;

namespace PhotoChronicles.Media;

/// <summary>Photos through Skia: JPEG, PNG, WebP, GIF, BMP. HEIC and RAW are not supported.</summary>
public sealed class PhotoThumbnailGenerator : IThumbnailGenerator
{
    private const int Quality = 80;
    private static readonly SKSamplingOptions Sampling = new(SKFilterMode.Linear, SKMipmapMode.Linear);

    public MediaKind Kind => MediaKind.Photo;

    public bool IsAvailable => true;

    // Decoding is CPU work without an async version, so it runs outside of the UI thread.
    public Task<bool> TryCreateAsync(
        string sourcePath, string targetPath, int size, CancellationToken cancellationToken) =>
        Task.Run(() => TryCreate(sourcePath, targetPath, size), cancellationToken);

    private static bool TryCreate(string sourcePath, string targetPath, int size)
    {
        using var codec = SKCodec.Create(sourcePath);
        if (codec is null)
        {
            return false;
        }

        using var decoded = Decode(codec, size);
        if (decoded is null)
        {
            return false;
        }

        using var thumbnail = DrawUpright(decoded, codec.EncodedOrigin, size);
        using var data = thumbnail.Encode(SKEncodedImageFormat.Jpeg, Quality);
        using var output = File.Create(targetPath);
        data.SaveTo(output);
        return true;
    }

    // JPEG can be decoded at a fraction of its size, which is many times faster for large photos.
    private static SKBitmap? Decode(SKCodec codec, int size)
    {
        var longestSide = Math.Max(codec.Info.Width, codec.Info.Height);
        var wanted = Math.Min(size, longestSide);
        var dimensions = codec.Info.Size;

        // The codec offers only some sizes and may round down, so take the smallest one that is large enough.
        for (var scale = (float)wanted / longestSide; scale < 1; scale *= 1.2f)
        {
            var candidate = codec.GetScaledDimensions(scale);
            if (Math.Max(candidate.Width, candidate.Height) >= wanted)
            {
                dimensions = candidate;
                break;
            }
        }

        var bitmap = new SKBitmap(new SKImageInfo(dimensions.Width, dimensions.Height));
        var result = codec.GetPixels(bitmap.Info, bitmap.GetPixels());

        // A truncated photo still shows its upper part.
        if (result is SKCodecResult.Success or SKCodecResult.IncompleteInput)
        {
            return bitmap;
        }

        bitmap.Dispose();
        return null;
    }

    private static SKImage DrawUpright(SKBitmap bitmap, SKEncodedOrigin origin, int size)
    {
        var isSideways = origin is SKEncodedOrigin.LeftTop or SKEncodedOrigin.RightTop
            or SKEncodedOrigin.RightBottom or SKEncodedOrigin.LeftBottom;
        var (width, height) = isSideways ? (bitmap.Height, bitmap.Width) : (bitmap.Width, bitmap.Height);
        var scale = Math.Min(1f, (float)size / Math.Max(width, height));

        using var surface = SKSurface.Create(new SKImageInfo(
            Math.Max(1, (int)Math.Round(width * scale)), Math.Max(1, (int)Math.Round(height * scale))));
        var canvas = surface.Canvas;
        canvas.Clear(SKColors.White);
        canvas.Scale(scale);
        canvas.Concat(UprightMatrix(origin, bitmap.Width, bitmap.Height));
        using var image = SKImage.FromBitmap(bitmap);
        canvas.DrawImage(image, 0, 0, Sampling);
        return surface.Snapshot();
    }

    /// <summary>Maps stored pixels to the upright picture, for each of the eight EXIF orientations.</summary>
    private static SKMatrix UprightMatrix(SKEncodedOrigin origin, int width, int height) => origin switch
    {
        SKEncodedOrigin.TopRight => new SKMatrix(-1, 0, width, 0, 1, 0, 0, 0, 1),
        SKEncodedOrigin.BottomRight => new SKMatrix(-1, 0, width, 0, -1, height, 0, 0, 1),
        SKEncodedOrigin.BottomLeft => new SKMatrix(1, 0, 0, 0, -1, height, 0, 0, 1),
        SKEncodedOrigin.LeftTop => new SKMatrix(0, 1, 0, 1, 0, 0, 0, 0, 1),
        SKEncodedOrigin.RightTop => new SKMatrix(0, -1, height, 1, 0, 0, 0, 0, 1),
        SKEncodedOrigin.RightBottom => new SKMatrix(0, -1, height, -1, 0, width, 0, 0, 1),
        SKEncodedOrigin.LeftBottom => new SKMatrix(0, 1, 0, -1, 0, width, 0, 0, 1),
        _ => SKMatrix.Identity,
    };
}
