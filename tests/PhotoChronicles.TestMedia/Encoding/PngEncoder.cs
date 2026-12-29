using System.IO.Compression;

namespace PhotoChronicles.TestMedia.Encoding;

/// <summary>Minimal 8-bit greyscale PNG with an optional eXIf chunk.</summary>
public static class PngEncoder
{
    public static byte[] Encode(string comment, byte[]? exifBlock) =>
    [
        0x89, .. "PNG\r\n"u8, 0x1A, 0x0A,
        .. Chunk("IHDR"u8,
            [.. BigEndian.UInt32(TestPattern.Width), .. BigEndian.UInt32(TestPattern.Height), 8, 0, 0, 0, 0]),
        .. exifBlock is null ? [] : Chunk("eXIf"u8, exifBlock),
        .. Chunk("tEXt"u8, [.. "Comment\0"u8, .. System.Text.Encoding.Latin1.GetBytes(comment)]),
        .. Chunk("IDAT"u8, Pixels(comment)),
        .. Chunk("IEND"u8, []),
    ];

    private static byte[] Pixels(string seed)
    {
        using var output = new MemoryStream();
        using (var zlib = new ZLibStream(output, CompressionLevel.Optimal))
        {
            for (var y = 0; y < TestPattern.Height; y++)
            {
                zlib.WriteByte(0); // no row filter
                for (var x = 0; x < TestPattern.Width; x++)
                {
                    zlib.WriteByte(TestPattern.Shade(seed, x / TestPattern.TileSize, y / TestPattern.TileSize));
                }
            }
        }

        return output.ToArray();
    }

    private static byte[] Chunk(ReadOnlySpan<byte> type, byte[] data)
    {
        byte[] content = [.. type, .. data];
        return [.. BigEndian.UInt32((uint)data.Length), .. content, .. BigEndian.UInt32(Crc32(content))];
    }

    private static uint Crc32(byte[] data)
    {
        var crc = uint.MaxValue;
        foreach (var value in data)
        {
            crc ^= value;
            for (var bit = 0; bit < 8; bit++)
            {
                crc = (crc & 1) == 0 ? crc >> 1 : (crc >> 1) ^ 0xEDB88320;
            }
        }

        return ~crc;
    }
}
