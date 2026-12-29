using PhotoChronicles.Core.Abstractions;
using PhotoChronicles.Core.Models;

namespace PhotoChronicles.UI.Sample;

/// <summary>Sample devices from the mockup.</summary>
public sealed class SampleDeviceRepository : IDeviceRepository
{
    private static readonly IReadOnlyList<DeviceProfile> Devices =
    [
        new(1, "Samsung", "SM-S918B", "", "Wojtek_Telefon", DeviceCategory.Phone, TimeSpan.Zero, 12_480),
        new(2, "GoPro", "HERO11 Black", "GX*", "GoPro", DeviceCategory.ActionCamera, TimeSpan.Zero, 1_932),
        new(3, "NIKON CORPORATION", "NIKON D5100", "", "Nikon_Stary", DeviceCategory.Camera, TimeSpan.FromHours(1), 8_215),
        new(4, "DJI", "DJI Mini 4 Pro", "DJI_*", "Dron", DeviceCategory.Drone, TimeSpan.Zero, 644),
        new(5, "", "", "*-WA*", "WhatsApp", DeviceCategory.Messenger, TimeSpan.Zero, 3_071),
    ];

    private static readonly IReadOnlyList<UnknownDevice> Unknown =
    [
        new("Apple", "iPhone 15", 23),
        new("Canon", "Canon EOS R50", 6),
    ];

    public Task<IReadOnlyList<DeviceProfile>> GetDevicesAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(Devices);

    public Task<IReadOnlyList<UnknownDevice>> GetUnknownDevicesAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(Unknown);

    public Task SaveAsync(DeviceProfile device, CancellationToken cancellationToken = default) => Task.CompletedTask;

    public Task AssignFilesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
}
