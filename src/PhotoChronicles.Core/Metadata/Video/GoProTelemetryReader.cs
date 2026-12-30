using System.Buffers.Binary;
using System.Text;
using PhotoChronicles.Core.Models;

namespace PhotoChronicles.Core.Metadata.Video;

/// <summary>What a GoPro camera wrote into the telemetry track. Position is null when GPS was off or had no signal.</summary>
public sealed record GoProTelemetry(string? Model, GeoPoint? Position);

/// <summary>
/// Reads the camera model and the first reliable position from GoPro telemetry (GPMF, https://github.com/gopro/gpmf-parser).
/// GPS5 is written by HERO5 to HERO11, GPS9 by HERO11 and HERO13. Other models do not record a position.
/// </summary>
public static class GoProTelemetryReader
{
    // One payload is about one second. A camera that has no signal after ten minutes will hardly find it later.
    private const int MaxPayloads = 600;
    private const int MaxPayloadSize = 1024 * 1024;
    private const int MinFix = 2;

    // Dilution of precision times 100. Without a signal cameras write 9999 next to the last known position.
    private const int MaxDilution = 1000;

    private sealed record Entry(string Key, char Type, int SampleSize, ReadOnlyMemory<byte> Data);

    /// <summary>Returns null when the file has no GoPro telemetry.</summary>
    /// <exception cref="IOException">The file is damaged or cannot be read.</exception>
    public static GoProTelemetry? Read(Stream stream, IReadOnlyList<Mp4Track> tracks)
    {
        if (tracks.FirstOrDefault(track => track is { IsGoPro: true, Format: "gpmd" }) is not { } telemetry)
        {
            return null;
        }

        string? model = null;
        foreach (var payload in ReadPayloads(stream, telemetry))
        {
            var devices = Parse(payload).Where(entry => entry.Key == "DEVC").Select(entry => Parse(entry.Data).ToList()).ToList();
            model ??= devices.Select(Model).FirstOrDefault(name => name is not null);

            var gpsStreams = devices
                .SelectMany(device => device)
                .Where(entry => entry.Key == "STRM")
                .Select(entry => Parse(entry.Data).GroupBy(item => item.Key).ToDictionary(group => group.Key, group => group.Last()))
                .Where(entries => entries.ContainsKey("GPS5") || entries.ContainsKey("GPS9"))
                .ToList();
            if (gpsStreams.Count == 0)
            {
                // GPS switched off in the camera: no payload will have it.
                break;
            }

            if (gpsStreams.Select(Position).FirstOrDefault(point => point is not null) is { } position)
            {
                return new GoProTelemetry(model, position);
            }
        }

        return new GoProTelemetry(model, null);
    }

    // GoPro writes one sample per chunk. In any other layout only the place of the first sample is certain.
    private static IEnumerable<ReadOnlyMemory<byte>> ReadPayloads(Stream stream, Mp4Track track)
    {
        var count = track.ChunkOffsets.Count == track.SampleSizes.Count
            ? Math.Min(track.ChunkOffsets.Count, MaxPayloads)
            : Math.Min(1, Math.Min(track.ChunkOffsets.Count, track.SampleSizes.Count));
        for (var index = 0; index < count; index++)
        {
            var (offset, size) = (track.ChunkOffsets[index], track.SampleSizes[index]);
            if (size is <= 0 or > MaxPayloadSize || offset < 0 || offset > stream.Length - size)
            {
                yield break;
            }

            yield return Mp4Reader.ReadAt(stream, offset, size);
        }
    }

    // Entry: key (4 bytes), type, sample size, number of samples (2 bytes), data padded to 4 bytes.
    private static IEnumerable<Entry> Parse(ReadOnlyMemory<byte> data)
    {
        while (data.Length >= 8)
        {
            var header = data.Span[..8];
            var sampleSize = header[5];
            var length = sampleSize * BinaryPrimitives.ReadUInt16BigEndian(header[6..]);
            if (header[0] == 0 || length > data.Length - 8)
            {
                yield break;
            }

            yield return new Entry(Encoding.Latin1.GetString(header[..4]), (char)header[4], sampleSize, data.Slice(8, length));
            data = data[Math.Min(8 + ((length + 3) & ~3), data.Length)..];
        }
    }

    // HERO5 calls itself just "Camera". Photos have "HERO6 Black", but telemetry "Hero6 Black".
    private static string? Model(IReadOnlyList<Entry> device)
    {
        const string prefix = "HERO";
        var name = device.FirstOrDefault(entry => entry.Key == "DVNM") is { } entry
            ? Encoding.Latin1.GetString(entry.Data.Span).Trim('\0', ' ')
            : "";
        return name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) ? prefix + name[prefix.Length..] : null;
    }

    private static GeoPoint? Position(Dictionary<string, Entry> stream)
    {
        if (!stream.TryGetValue("SCAL", out var scale) || scale is not { Type: 'l', Data.Length: >= 8 })
        {
            return null;
        }

        var latitudeScale = Int32(scale.Data, 0);
        var longitudeScale = Int32(scale.Data, 4);
        if (latitudeScale == 0 || longitudeScale == 0)
        {
            return null;
        }

        if (stream.TryGetValue("GPS9", out var gps9) && gps9.SampleSize == 32)
        {
            // Every sample ends with its own precision and fix.
            return FirstPoint(gps9, sample => IsReliable(UInt16(sample, 30), UInt16(sample, 28)));
        }

        return stream.TryGetValue("GPS5", out var gps5) && gps5.SampleSize == 20
            && stream.TryGetValue("GPSF", out var fix) && fix.Data.Length >= 4
            && stream.TryGetValue("GPSP", out var dilution) && dilution.Data.Length >= 2
            && IsReliable(Int32(fix.Data, 0), UInt16(dilution.Data, 0))
                ? FirstPoint(gps5, _ => true)
                : null;

        GeoPoint? FirstPoint(Entry gps, Func<ReadOnlyMemory<byte>, bool> isReliable)
        {
            for (var start = 0; start + gps.SampleSize <= gps.Data.Length; start += gps.SampleSize)
            {
                var sample = gps.Data.Slice(start, gps.SampleSize);
                if (isReliable(sample)
                    && GeoPoint.FromDevice(
                        (double)Int32(sample, 0) / latitudeScale, (double)Int32(sample, 4) / longitudeScale) is { } point)
                {
                    return point;
                }
            }

            return null;
        }
    }

    private static bool IsReliable(int fix, int dilution) => fix >= MinFix && dilution < MaxDilution;

    private static int Int32(ReadOnlyMemory<byte> data, int start) => BinaryPrimitives.ReadInt32BigEndian(data.Span[start..]);

    private static int UInt16(ReadOnlyMemory<byte> data, int start) => BinaryPrimitives.ReadUInt16BigEndian(data.Span[start..]);
}
