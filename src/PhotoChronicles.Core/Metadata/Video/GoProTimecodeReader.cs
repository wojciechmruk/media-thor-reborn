using System.Buffers.Binary;

namespace PhotoChronicles.Core.Metadata.Video;

/// <summary>
/// Reads the local time of day from the timecode track of GoPro videos. Other cameras are ignored, because
/// their timecode usually counts from zero.
/// </summary>
public static class GoProTimecodeReader
{
    private const int DescriptionSize = 41;

    /// <summary>Returns null when there is no GoPro timecode.</summary>
    /// <exception cref="IOException">The file is damaged or cannot be read.</exception>
    public static TimeOnly? Read(Stream stream, IReadOnlyList<Mp4Track> tracks) =>
        tracks
            .Where(track => track is { IsGoPro: true, Format: "tmcd" })
            .Select(track => ReadTime(stream, track))
            .FirstOrDefault(time => time is not null);

    private static TimeOnly? ReadTime(Stream stream, Mp4Track track)
    {
        var description = track.Description;
        if (description.Length < DescriptionSize || track.ChunkOffsets.Count == 0)
        {
            return null;
        }

        var isDropFrame = (description[31] & 1) == 1;
        var timescale = BinaryPrimitives.ReadUInt32BigEndian(description.AsSpan(32));
        var frameDuration = BinaryPrimitives.ReadUInt32BigEndian(description.AsSpan(36));
        var framesPerSecond = description[40];
        var offset = track.ChunkOffsets[0];
        if (timescale == 0 || framesPerSecond == 0 || offset < 0 || offset > stream.Length - 4)
        {
            return null;
        }

        var frames = BinaryPrimitives.ReadUInt32BigEndian(Mp4Reader.ReadAt(stream, offset, 4));

        // Drop-frame timecode follows the real clock; the other kind counts whole frames per second.
        var seconds = isDropFrame ? (double)frames * frameDuration / timescale : (double)frames / framesPerSecond;
        return seconds < TimeSpan.SecondsPerDay ? TimeOnly.FromTimeSpan(TimeSpan.FromSeconds(seconds)) : null;
    }
}
