using PhotoChronicles.Core.Planning;

namespace PhotoChronicles.Core.Abstractions;

public interface ISettingsRepository
{
    Task<TargetLayout> GetLayoutAsync(CancellationToken cancellationToken = default);

    Task SetLayoutAsync(TargetLayout layout, CancellationToken cancellationToken = default);
}
