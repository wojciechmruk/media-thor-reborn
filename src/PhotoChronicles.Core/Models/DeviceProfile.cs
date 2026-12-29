namespace PhotoChronicles.Core.Models;

/// <summary>Znane urządzenie: mapowanie Make/Model na alias, kategorię i offset zegara.</summary>
public sealed record DeviceProfile(
    string Make,
    string Model,
    string Alias,
    DeviceCategory Category,
    TimeSpan ClockOffset,
    int FileCount);
