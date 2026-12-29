using PhotoChronicles.Core.Models;

namespace PhotoChronicles.Core.Abstractions;

public sealed record PlaceProgress(int TotalPlaces, int DonePlaces);

public interface IPlaceFinder
{
    /// <summary>
    /// Asks the internet service about areas not known yet and remembers the answers. This is the only operation
    /// that sends anything outside, so it runs only at the request of the user.
    /// </summary>
    /// <exception cref="HttpRequestException">The service is not available. Places found so far are kept.</exception>
    Task FindAsync(
        IReadOnlyCollection<GeoPoint> points,
        IProgress<PlaceProgress>? progress = null,
        CancellationToken cancellationToken = default);
}
