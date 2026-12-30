using System.Buffers.Binary;
using System.Text;

namespace PhotoChronicles.Core.Metadata.Video;

/// <summary>Lists the tracks of an MP4 file. MetadataExtractor does not expose data tracks such as timecode and telemetry.</summary>
public static class Mp4Reader
{
    // Enough for the tables of data tracks. The longer tables of picture and sound are not needed.
    private const int MaxBoxSize = 64 * 1024;
    private static readonly HashSet<string> Containers = ["moov", "trak", "mdia", "minf", "stbl"];

    private sealed class TrackBuilder
    {
        public string Handler { get; set; } = "";
        public byte[] Description { get; set; } = [];
        public IReadOnlyList<long> ChunkOffsets { get; set; } = [];
        public IReadOnlyList<int> SampleSizes { get; set; } = [];

        public Mp4Track Build() => new(
            Handler,
            Description.Length >= 16 ? Encoding.Latin1.GetString(Description, 12, 4) : "",
            Description,
            ChunkOffsets,
            SampleSizes);
    }

    /// <summary>Returns an empty list when the stream is not an MP4 file.</summary>
    /// <exception cref="IOException">The file is damaged or cannot be read.</exception>
    public static IReadOnlyList<Mp4Track> ReadTracks(Stream stream)
    {
        var tracks = new List<TrackBuilder>();
        ReadBoxes(stream, 0, stream.Length, tracks);
        return tracks.Select(track => track.Build()).ToList();
    }

    public static byte[] ReadAt(Stream stream, long position, int count)
    {
        var buffer = new byte[count];
        stream.Position = position;
        stream.ReadExactly(buffer);
        return buffer;
    }

    private static void ReadBoxes(Stream stream, long start, long end, List<TrackBuilder> tracks)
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

    private static void ReadBox(Stream stream, string type, long start, long end, List<TrackBuilder> tracks)
    {
        if (type == "trak")
        {
            tracks.Add(new TrackBuilder());
        }

        if (Containers.Contains(type))
        {
            ReadBoxes(stream, start, end, tracks);
            return;
        }

        if (tracks.LastOrDefault() is not { } track || type is not ("hdlr" or "stsd" or "stsz" or "stco" or "co64"))
        {
            return;
        }

        var data = ReadAt(stream, start, (int)Math.Min(end - start, MaxBoxSize));
        switch (type)
        {
            // QuickTime files have a second handler, inside "minf", that says nothing about the track.
            case "hdlr" when track.Handler.Length == 0:
                track.Handler = Encoding.Latin1.GetString(data);
                break;
            case "stsd":
                track.Description = data;
                break;
            case "stsz":
                track.SampleSizes = ReadSampleSizes(data);
                break;
            case "stco":
                track.ChunkOffsets = ReadTable(data, 8, 4, bytes => (long)BinaryPrimitives.ReadUInt32BigEndian(bytes));
                break;
            case "co64":
                track.ChunkOffsets = ReadTable(data, 8, 8, BinaryPrimitives.ReadInt64BigEndian);
                break;
        }
    }

    private static IReadOnlyList<int> ReadSampleSizes(byte[] data)
    {
        if (data.Length < 12)
        {
            return [];
        }

        // A common size replaces the table when all samples are equal.
        var commonSize = BinaryPrimitives.ReadInt32BigEndian(data.AsSpan(4));
        var count = Math.Clamp(BinaryPrimitives.ReadInt32BigEndian(data.AsSpan(8)), 0, MaxBoxSize / 4);
        return commonSize > 0
            ? Enumerable.Repeat(commonSize, count).ToList()
            : ReadTable(data, 12, 4, BinaryPrimitives.ReadInt32BigEndian);
    }

    private delegate T ReadValue<out T>(ReadOnlySpan<byte> bytes);

    private static List<T> ReadTable<T>(byte[] data, int start, int entrySize, ReadValue<T> read)
    {
        var values = new List<T>();
        for (var position = start; position + entrySize <= data.Length; position += entrySize)
        {
            values.Add(read(data.AsSpan(position, entrySize)));
        }

        return values;
    }
}
