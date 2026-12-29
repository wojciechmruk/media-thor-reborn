using PhotoChronicles.Core.Models;

namespace PhotoChronicles.Core.Abstractions;

public interface IDeviceRepository
{
    Task<IReadOnlyList<DeviceProfile>> GetDevicesAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<UnknownDevice>> GetUnknownDevicesAsync(CancellationToken cancellationToken = default);
}
