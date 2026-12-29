using System.Globalization;

namespace PhotoChronicles.TestMedia.Encoding;

/// <summary>MP4 container with headers only: metadata can be read, but there is no picture to play.</summary>
public static class Mp4Encoder
{
    private const uint Timescale = 1000;
    private const uint DurationMs = 5000;
    private const int FixedPointOne = 0x10000;
    private static readonly DateTime Epoch = new(1904, 1, 1);

    /// <param name="created">Value of the creation field (UTC by specification), or null for a zero field.</param>
    public static byte[] Encode(string comment, DateTime? created, double? latitude = null, double? longitude = null)
    {
        var time = BigEndian.UInt32(created is null ? 0 : (uint)(created.Value - Epoch).TotalSeconds);
        return
        [
            .. Box("ftyp"u8, [.. "isom"u8, .. BigEndian.UInt32(512), .. "isommp42"u8]),
            .. Box("free"u8, System.Text.Encoding.UTF8.GetBytes(comment)),
            .. Box("moov"u8,
            [
                .. MovieHeader(time),
                .. Box("trak"u8, [.. TrackHeader(time), .. Box("mdia"u8, [.. MediaHeader(time), .. Handler()])]),
                .. latitude is { } lat && longitude is { } lon ? Box("udta"u8, Location(lat, lon)) : [],
            ]),
        ];
    }

    private static byte[] MovieHeader(byte[] time) => Box("mvhd"u8,
    [
        .. new byte[4], .. time, .. time, .. BigEndian.UInt32(Timescale), .. BigEndian.UInt32(DurationMs),
        .. BigEndian.UInt32(FixedPointOne), 1, 0, .. new byte[10], .. Matrix(), .. new byte[24], .. BigEndian.UInt32(2),
    ]);

    private static byte[] TrackHeader(byte[] time) => Box("tkhd"u8,
    [
        0, 0, 0, 3, .. time, .. time, .. BigEndian.UInt32(1), .. new byte[4], .. BigEndian.UInt32(DurationMs),
        .. new byte[16], .. Matrix(),
        .. BigEndian.UInt32(TestPattern.Width * FixedPointOne), .. BigEndian.UInt32(TestPattern.Height * FixedPointOne),
    ]);

    private static byte[] MediaHeader(byte[] time) => Box("mdhd"u8,
    [
        .. new byte[4], .. time, .. time, .. BigEndian.UInt32(Timescale), .. BigEndian.UInt32(DurationMs),
        0x55, 0xC4, 0, 0, // undetermined language
    ]);

    private static byte[] Handler() => Box("hdlr"u8, [.. new byte[8], .. "vide"u8, .. new byte[12], .. "Video\0"u8]);

    /// <summary>ISO 6709 position in the Android "©xyz" box.</summary>
    private static byte[] Location(double latitude, double longitude)
    {
        var text = string.Create(CultureInfo.InvariantCulture,
            $"{latitude:+00.0000;-00.0000}{longitude:+000.0000;-000.0000}/");
        return Box([0xA9, .. "xyz"u8],
            [.. BigEndian.UInt16(text.Length), 0x15, 0xC7, .. System.Text.Encoding.ASCII.GetBytes(text)]);
    }

    private static byte[] Matrix() =>
    [
        .. BigEndian.UInt32(FixedPointOne), .. new byte[12],
        .. BigEndian.UInt32(FixedPointOne), .. new byte[12],
        .. BigEndian.UInt32(0x40000000),
    ];

    private static byte[] Box(ReadOnlySpan<byte> type, byte[] content) =>
        [.. BigEndian.UInt32((uint)content.Length + 8), .. type, .. content];
}
