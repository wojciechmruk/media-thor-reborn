using PhotoChronicles.Core.Models;

namespace PhotoChronicles.Core.Abstractions;

public interface IDeviceRepository
{
    Task<IReadOnlyList<DeviceProfile>> GetDevicesAsync(CancellationToken cancellationToken = default);

    /// <summary>Returns devices found in files that no profile recognizes.</summary>
    Task<IReadOnlyList<UnknownDevice>> GetUnknownDevicesAsync(CancellationToken cancellationToken = default);

    /// <summary>Adds the profile when its Id is 0 and updates it otherwise. The same make and model is saved once.</summary>
    Task SaveAsync(DeviceProfile device, CancellationToken cancellationToken = default);

    /// <summary>Links files to profiles: by make and model, or by file name when a file has neither.</summary>
    Task AssignFilesAsync(CancellationToken cancellationToken = default);
}
