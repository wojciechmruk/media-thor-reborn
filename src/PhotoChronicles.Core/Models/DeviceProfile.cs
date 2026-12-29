namespace PhotoChronicles.Core.Models;

/// <summary>A known device: maps Make/Model to an alias, category and clock offset.</summary>
public sealed record DeviceProfile(
    string Make,
    string Model,
    string Alias,
    DeviceCategory Category,
    TimeSpan ClockOffset,
    int FileCount);
