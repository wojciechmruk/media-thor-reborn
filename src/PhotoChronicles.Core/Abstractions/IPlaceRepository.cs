using PhotoChronicles.Core.Places;

namespace PhotoChronicles.Core.Abstractions;

public interface IPlaceRepository
{
    Task<IReadOnlyList<KnownPlace>> GetAsync(CancellationToken cancellationToken = default);

    /// <summary>Adds the place or replaces the one saved for the same position.</summary>
    Task SaveAsync(KnownPlace place, CancellationToken cancellationToken = default);
}
