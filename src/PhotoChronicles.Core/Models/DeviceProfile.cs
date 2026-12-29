namespace PhotoChronicles.Core.Models;

/// <summary>A known device: maps Make/Model to an alias, category and clock offset. Id is 0 until it is saved.</summary>
/// <param name="FileNamePattern">GLOB pattern that recognizes files without EXIF, e.g. "GX*"; may be empty.</param>
public sealed record DeviceProfile(
    long Id,
    string Make,
    string Model,
    string FileNamePattern,
    string Alias,
    DeviceCategory Category,
    TimeSpan ClockOffset,
    int FileCount);
