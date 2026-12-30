using System.Globalization;
using System.Text.RegularExpressions;
using PhotoChronicles.Core.Models;

namespace PhotoChronicles.Core.Metadata.Video;

/// <summary>Reads the first position from the subtitle file that DJI drones save next to a video: DJI_0001.MP4, DJI_0001.SRT.</summary>
public static partial class SubtitlePositionReader
{
    private static readonly string[] Extensions = [".SRT", ".srt"];

    /// <summary>Returns null when there is no such file or the drone had no signal.</summary>
    /// <exception cref="IOException">The subtitle file cannot be read.</exception>
    public static GeoPoint? Read(string videoPath) =>
        Extensions
            .Select(extension => Path.ChangeExtension(videoPath, extension))
            .Where(File.Exists)
            .Take(1)
            .SelectMany(File.ReadLines)
            .Select(ParseLine)
            .FirstOrDefault(point => point is not null);

    private static GeoPoint? ParseLine(string line)
    {
        var match = PositionPattern().Match(line);
        return match.Success ? GeoPoint.FromDevice(Number("latitude"), Number("longitude")) : null;

        double Number(string group) => double.Parse(match.Groups[group].Value, CultureInfo.InvariantCulture);
    }

    // Older drones misspell the second word as "longtitude".
    [GeneratedRegex(@"\[latitude\s*:\s*(?<latitude>-?[0-9]+\.[0-9]+)\]\s*\[longt?itude\s*:\s*(?<longitude>-?[0-9]+\.[0-9]+)\]")]
    private static partial Regex PositionPattern();
}
