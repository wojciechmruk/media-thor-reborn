using PhotoChronicles.Core.Abstractions;
using PhotoChronicles.Core.Models;
using PhotoChronicles.Core.Places;

namespace PhotoChronicles.UI.Sample;

/// <summary>Demo mode never uses the internet.</summary>
public sealed class SamplePlaces : IPlaceRepository, IPlaceFinder
{
    public Task<IReadOnlyList<KnownPlace>> GetAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<KnownPlace>>([]);

    public Task SaveAsync(KnownPlace place, CancellationToken cancellationToken = default) => Task.CompletedTask;

    public Task FindAsync(
        IReadOnlyCollection<GeoPoint> points, IProgress<PlaceProgress>? progress = null,
        CancellationToken cancellationToken = default) => Task.CompletedTask;
}
