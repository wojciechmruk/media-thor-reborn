using PhotoChronicles.Core.Abstractions;
using PhotoChronicles.Core.Models;

namespace PhotoChronicles.UI.Sample;

/// <summary>Dane przykładowe urządzeń z makiety.</summary>
public sealed class SampleDeviceRepository : IDeviceRepository
{
    private static readonly IReadOnlyList<DeviceProfile> Devices =
    [
        new("Samsung", "SM-S918B", "Wojtek_Telefon", DeviceCategory.Phone, TimeSpan.Zero, 12_480),
        new("GoPro", "HERO11 Black", "GoPro", DeviceCategory.ActionCamera, TimeSpan.Zero, 1_932),
        new("NIKON CORPORATION", "NIKON D5100", "Nikon_Stary", DeviceCategory.Camera, TimeSpan.FromHours(1), 8_215),
        new("DJI", "DJI Mini 4 Pro", "Dron", DeviceCategory.Drone, TimeSpan.Zero, 644),
        new("—", "WhatsApp (brak EXIF)", "WhatsApp", DeviceCategory.Messenger, TimeSpan.Zero, 3_071),
    ];

    private static readonly IReadOnlyList<UnknownDevice> Unknown =
    [
        new("Apple · iPhone 15", 23, string.Empty),
        new("Canon · Canon EOS R50", 6, string.Empty),
    ];

    public Task<IReadOnlyList<DeviceProfile>> GetDevicesAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(Devices);

    public Task<IReadOnlyList<UnknownDevice>> GetUnknownDevicesAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(Unknown);
}
