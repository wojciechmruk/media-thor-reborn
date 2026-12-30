namespace PhotoChronicles.TestMedia.Encoding;

/// <summary>One second of GoPro telemetry (GPMF).</summary>
public static class GoProTelemetryEncoder
{
    private const double Scale = 10_000_000;

    /// <summary>GPS switched off: only the sensors.</summary>
    public static byte[] WithoutGps(string model) => Device(model, []);

    /// <summary>The older format: fix (0, 2 or 3) and precision (times 100) are common for the whole second.</summary>
    public static byte[] Gps5(string model, double latitude, double longitude, int fix = 3, int dilution = 200) =>
        Device(model, Entry("STRM"u8, 0, 1,
        [
            .. Entry("GPSF"u8, 'L', 4, Number(fix)),
            .. Entry("GPSP"u8, 'S', 2, BigEndian.UInt16(dilution)),
            .. Entry("SCAL"u8, 'l', 4, [.. Number(Scale), .. Number(Scale), .. Number(1000), .. Number(1000), .. Number(100)]),
            .. Entry("GPS5"u8, 'l', 20, [.. Number(latitude * Scale), .. Number(longitude * Scale), .. new byte[12]]),
        ]));

    /// <summary>The newer format: every sample has its own fix and precision.</summary>
    public static byte[] Gps9(string model, double latitude, double longitude, int fix = 3, int dilution = 200) =>
        Device(model, Entry("STRM"u8, 0, 1,
        [
            .. Entry("SCAL"u8, 'l', 4,
            [
                .. Number(Scale), .. Number(Scale), .. Number(1000), .. Number(1000), .. Number(100),
                .. Number(1), .. Number(1000), .. Number(100), .. Number(1),
            ]),
            .. Entry("GPS9"u8, '?', 32,
            [
                .. Number(latitude * Scale), .. Number(longitude * Scale), .. new byte[20],
                .. BigEndian.UInt16(dilution), .. BigEndian.UInt16(fix),
            ]),
        ]));

    private static byte[] Device(string model, byte[] gps) => Entry("DEVC"u8, 0, 1,
    [
        .. Entry("DVNM"u8, 'c', 1, System.Text.Encoding.ASCII.GetBytes(model)),
        .. Entry("STRM"u8, 0, 1, Entry("ACCL"u8, 's', 6, new byte[6])),
        .. gps,
    ]);

    private static byte[] Entry(ReadOnlySpan<byte> key, int type, byte sampleSize, byte[] data) =>
    [
        .. key, (byte)type, sampleSize, .. BigEndian.UInt16(data.Length / sampleSize), .. data, .. new byte[-data.Length & 3],
    ];

    private static byte[] Number(double value) => BigEndian.UInt32(unchecked((uint)(int)Math.Round(value)));
}
