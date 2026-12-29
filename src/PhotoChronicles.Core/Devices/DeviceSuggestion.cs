using PhotoChronicles.Core.Models;

namespace PhotoChronicles.Core.Devices;

/// <param name="FileNamePattern">GLOB pattern for videos, which rarely say what recorded them.</param>
public sealed record DeviceSuggestion(string Alias, DeviceCategory Category, string FileNamePattern)
{
    private static readonly HashSet<string> PhoneMakes = new(StringComparer.OrdinalIgnoreCase)
    {
        "Apple", "Asus", "Google", "Honor", "Huawei", "Motorola", "Nokia", "OnePlus", "Oppo", "Realme", "Samsung",
        "Vivo", "Xiaomi",
    };

    /// <summary>Starting values for naming a new device, based on its maker.</summary>
    public static DeviceSuggestion For(string make, string model) => make.ToUpperInvariant() switch
    {
        "GOPRO" => new("GoPro", DeviceCategory.ActionCamera, "G[XHLO][0-9P]*"),
        "DJI" => new("DJI", DeviceCategory.Drone, "DJI_*"),
        _ when PhoneMakes.Contains(make) => new(make, DeviceCategory.Phone, "VID_*"),
        _ => new(make.Length > 0 ? make : model, DeviceCategory.Camera, string.Empty),
    };
}
