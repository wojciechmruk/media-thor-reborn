namespace PhotoChronicles.TestMedia.Encoding;

/// <summary>Minimal baseline greyscale JPEG: every 8x8 block has a single shade.</summary>
public static class JpegEncoder
{
    // Standard luminance DC table (ITU T.81, K.3): code and length for each difference category.
    private static readonly (int Code, int Length)[] DcCodes =
    [
        (0b00, 2), (0b010, 3), (0b011, 3), (0b100, 3), (0b101, 3), (0b110, 3),
        (0b1110, 4), (0b11110, 5), (0b111110, 6), (0b1111110, 7), (0b11111110, 8), (0b111111110, 9),
    ];

    private static readonly byte[] DcTable =
        [0x00, 0, 1, 5, 1, 1, 1, 1, 1, 1, 0, 0, 0, 0, 0, 0, 0, 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11];

    // The only AC symbol is "end of block", encoded as a single 0 bit.
    private static readonly byte[] AcTable = [0x10, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0x00];

    /// <param name="comment">Stored in the file, which also makes its hash unique.</param>
    /// <param name="exifBlock">TIFF block from <see cref="ExifEncoder"/>, or null for no EXIF.</param>
    public static byte[] Encode(string comment, byte[]? exifBlock) =>
    [
        0xFF, 0xD8,
        .. exifBlock is null ? [] : Segment(0xE1, [.. "Exif\0\0"u8, .. exifBlock]),
        .. Segment(0xFE, System.Text.Encoding.UTF8.GetBytes(comment)),
        .. Segment(0xDB, [0, .. Enumerable.Repeat((byte)8, 64)]),
        .. Segment(0xC0,
            [8, .. BigEndian.UInt16(TestPattern.Height), .. BigEndian.UInt16(TestPattern.Width), 1, 1, 0x11, 0]),
        .. Segment(0xC4, DcTable),
        .. Segment(0xC4, AcTable),
        .. Segment(0xDA, [1, 1, 0x00, 0, 63, 0]),
        .. Scan(comment),
        0xFF, 0xD9,
    ];

    private static byte[] Segment(byte marker, byte[] payload) =>
        [0xFF, marker, .. BigEndian.UInt16(payload.Length + 2), .. payload];

    private static List<byte> Scan(string seed)
    {
        var bytes = new List<byte>();
        var buffer = 0;
        var bitCount = 0;
        var previous = 0;

        for (var row = 0; row < TestPattern.Height / TestPattern.TileSize; row++)
        {
            for (var column = 0; column < TestPattern.Width / TestPattern.TileSize; column++)
            {
                var level = TestPattern.Shade(seed, column, row) - 128;
                WriteBlock(level - previous);
                previous = level;
            }
        }

        while (bitCount != 0)
        {
            WriteBits(1, 1);
        }

        return bytes;

        void WriteBlock(int difference)
        {
            var category = difference == 0 ? 0 : (int)Math.Log2(Math.Abs(difference)) + 1;
            WriteBits(DcCodes[category].Code, DcCodes[category].Length);
            WriteBits(difference < 0 ? difference + (1 << category) - 1 : difference, category);
            WriteBits(0, 1);
        }

        void WriteBits(int value, int length)
        {
            for (var bit = length - 1; bit >= 0; bit--)
            {
                buffer = (buffer << 1) | ((value >> bit) & 1);
                if (++bitCount < 8)
                {
                    continue;
                }

                bytes.Add((byte)buffer);
                if (buffer == 0xFF)
                {
                    bytes.Add(0);
                }

                buffer = 0;
                bitCount = 0;
            }
        }
    }
}
