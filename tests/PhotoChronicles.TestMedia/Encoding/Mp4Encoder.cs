using System.Globalization;

namespace PhotoChronicles.TestMedia.Encoding;

/// <summary>MP4 container with headers only: metadata can be read, but there is no picture to play.</summary>
public static class Mp4Encoder
{
    private const uint Timescale = 1000;
    private const uint DurationMs = 5000;
    private const int BoxHeaderSize = 8;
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
                .. Box("trak"u8, [.. TrackHeader(time), .. Box("mdia"u8, [.. MediaHeader(time), .. Handler("vide"u8, "Video"u8)])]),
                .. latitude is { } lat && longitude is { } lon ? Box("udta"u8, Location(lat, lon)) : [],
            ]),
        ];
    }

    /// <summary>GoPro video: creation date in UTC and a timecode track holding the local time of day.</summary>
    public static byte[] EncodeGoPro(string comment, DateTime createdUtc, TimeOnly localTime)
    {
        const int framesPerSecond = 60;
        var time = BigEndian.UInt32((uint)(createdUtc - Epoch).TotalSeconds);
        var fileType = Box("ftyp"u8, [.. "mp41"u8, .. BigEndian.UInt32(0), .. "mp41"u8]);
        var frames = (uint)localTime.ToTimeSpan().TotalSeconds * framesPerSecond;
        byte[] description =
        [
            .. new byte[4], .. BigEndian.UInt32(1),
            .. BigEndian.UInt32(34), .. "tmcd"u8, .. new byte[6], 0, 1, .. new byte[8],
            .. BigEndian.UInt32(framesPerSecond * 1000), .. BigEndian.UInt32(1000), framesPerSecond, 0,
        ];
        byte[] chunkOffsets =
            [.. new byte[4], .. BigEndian.UInt32(1), .. BigEndian.UInt32((uint)fileType.Length + BoxHeaderSize)];

        return
        [
            .. fileType,
            .. Box("mdat"u8, BigEndian.UInt32(frames)),
            .. Box("free"u8, System.Text.Encoding.UTF8.GetBytes(comment)),
            .. Box("moov"u8,
            [
                .. MovieHeader(time),
                .. Box("trak"u8,
                [
                    .. TrackHeader(time),
                    .. Box("mdia"u8,
                    [
                        .. MediaHeader(time),
                        .. Handler("tmcd"u8, "GoPro TCD"u8),
                        .. Box("minf"u8,
                            Box("stbl"u8, [.. Box("stsd"u8, description), .. Box("stco"u8, chunkOffsets)])),
                    ]),
                ]),
            ]),
        ];
    }

    /// <summary>GoPro video with a telemetry track, one payload per second.</summary>
    public static byte[] EncodeGoProTelemetry(string comment, DateTime createdUtc, params byte[][] payloads)
    {
        var time = BigEndian.UInt32((uint)(createdUtc - Epoch).TotalSeconds);
        var fileType = Box("ftyp"u8, [.. "mp41"u8, .. BigEndian.UInt32(0), .. "mp41"u8]);
        var offsets = new List<byte>();
        var offset = fileType.Length + BoxHeaderSize;
        foreach (var payload in payloads)
        {
            offsets.AddRange(BigEndian.UInt32((uint)offset));
            offset += payload.Length;
        }

        var count = BigEndian.UInt32((uint)payloads.Length);
        return
        [
            .. fileType,
            .. Box("mdat"u8, payloads.SelectMany(payload => payload).ToArray()),
            .. Box("free"u8, System.Text.Encoding.UTF8.GetBytes(comment)),
            .. Box("moov"u8,
            [
                .. MovieHeader(time),
                .. Box("trak"u8,
                [
                    .. TrackHeader(time),
                    .. Box("mdia"u8,
                    [
                        .. MediaHeader(time),
                        .. Handler("meta"u8, "GoPro MET"u8),
                        .. Box("minf"u8, Box("stbl"u8,
                        [
                            .. Box("stsd"u8,
                                [.. new byte[4], .. BigEndian.UInt32(1), .. BigEndian.UInt32(16), .. "gpmd"u8, .. new byte[6], 0, 1]),
                            .. Box("stsz"u8,
                            [
                                .. new byte[8], .. count,
                                .. payloads.SelectMany(payload => BigEndian.UInt32((uint)payload.Length)),
                            ]),
                            .. Box("stco"u8, [.. new byte[4], .. count, .. offsets]),
                        ])),
                    ]),
                ]),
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

    private static byte[] Handler(ReadOnlySpan<byte> type, ReadOnlySpan<byte> name) =>
        Box("hdlr"u8, [.. new byte[8], .. type, .. new byte[12], .. name, 0]);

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
