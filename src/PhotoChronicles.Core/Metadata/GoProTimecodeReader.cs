using System.Buffers.Binary;
using System.Text;

namespace PhotoChronicles.Core.Metadata;

/// <summary>
/// Reads the local time of day from the timecode track of GoPro videos. Other cameras are ignored, because
/// their timecode usually counts from zero. MetadataExtractor does not expose this track.
/// </summary>
public static class GoProTimecodeReader
{
    private const int MaxDescriptionSize = 4096;
    private static readonly HashSet<string> Containers = ["moov", "trak", "mdia", "minf", "stbl"];

    private sealed class Track
    {
        public bool IsGoPro { get; set; }
        public (uint Timescale, uint FrameDuration, byte FramesPerSecond, bool DropFrame)? Format { get; set; }
        public long? SampleOffset { get; set; }
    }

    /// <summary>Returns null when the stream is not an MP4 file with a GoPro timecode.</summary>
    /// <exception cref="IOException">The file is damaged or cannot be read.</exception>
    public static TimeOnly? Read(Stream stream)
    {
        var tracks = new List<Track>();
        ReadBoxes(stream, 0, stream.Length, tracks);

        return tracks
            .Where(track => track.IsGoPro)
            .Select(track => ReadTime(stream, track))
            .FirstOrDefault(time => time is not null);
    }

    private static void ReadBoxes(Stream stream, long start, long end, List<Track> tracks)
    {
        var position = start;
        while (position + 8 <= end)
        {
            var header = ReadAt(stream, position, 8);
            long size = BinaryPrimitives.ReadUInt32BigEndian(header);
            var type = Encoding.Latin1.GetString(header, 4, 4);
            var headerSize = 8;
            if (size == 1 && position + 16 <= end)
            {
                size = BinaryPrimitives.ReadInt64BigEndian(ReadAt(stream, position + 8, 8));
                headerSize = 16;
            }
            else if (size == 0)
            {
                size = end - position;
            }

            if (size < headerSize || size > end - position)
            {
                return;
            }

            ReadBox(stream, type, position + headerSize, position + size, tracks);
            position += size;
        }
    }

    private static void ReadBox(Stream stream, string type, long start, long end, List<Track> tracks)
    {
        if (type == "trak")
        {
            tracks.Add(new Track());
        }

        if (Containers.Contains(type))
        {
            ReadBoxes(stream, start, end, tracks);
            return;
        }

        if (tracks.LastOrDefault() is not { } track || type is not ("hdlr" or "stsd" or "stco" or "co64"))
        {
            return;
        }

        var data = ReadAt(stream, start, (int)Math.Min(end - start, MaxDescriptionSize));
        switch (type)
        {
            case "hdlr":
                track.IsGoPro |= Encoding.Latin1.GetString(data).Contains("GoPro", StringComparison.Ordinal);
                break;
            case "stsd" when data.Length >= 41 && Encoding.Latin1.GetString(data, 12, 4) == "tmcd":
                track.Format = (
                    BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(32)),
                    BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(36)),
                    data[40],
                    (data[31] & 1) == 1);
                break;
            case "stco" when data.Length >= 12:
                track.SampleOffset = BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(8));
                break;
            case "co64" when data.Length >= 16:
                track.SampleOffset = BinaryPrimitives.ReadInt64BigEndian(data.AsSpan(8));
                break;
        }
    }

    private static TimeOnly? ReadTime(Stream stream, Track track)
    {
        if (track.Format is not { Timescale: > 0, FramesPerSecond: > 0 } format
            || track.SampleOffset is not { } offset || offset < 0 || offset > stream.Length - 4)
        {
            return null;
        }

        var frames = BinaryPrimitives.ReadUInt32BigEndian(ReadAt(stream, offset, 4));

        // Drop-frame timecode follows the real clock; the other kind counts whole frames per second.
        var seconds = format.DropFrame
            ? (double)frames * format.FrameDuration / format.Timescale
            : (double)frames / format.FramesPerSecond;
        return seconds < TimeSpan.SecondsPerDay ? TimeOnly.FromTimeSpan(TimeSpan.FromSeconds(seconds)) : null;
    }

    private static byte[] ReadAt(Stream stream, long position, int count)
    {
        var buffer = new byte[count];
        stream.Position = position;
        stream.ReadExactly(buffer);
        return buffer;
    }
}
