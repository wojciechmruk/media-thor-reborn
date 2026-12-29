using PhotoChronicles.Core.Abstractions;
using PhotoChronicles.Core.Models;

namespace PhotoChronicles.Core.Places;

public sealed class PlaceFinder(IPlaceRepository places, IGeocoder geocoder) : IPlaceFinder
{
    public async Task FindAsync(
        IReadOnlyCollection<GeoPoint> points,
        IProgress<PlaceProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        var areas = PlaceBook.FindNewAreas(await places.GetAsync(cancellationToken), points);
        for (var done = 0; done < areas.Count; done++)
        {
            progress?.Report(new PlaceProgress(areas.Count, done));

            // Saved one by one, so nothing is asked twice after an interruption.
            await places.SaveAsync(await geocoder.FindAsync(areas[done], cancellationToken), cancellationToken);
        }

        progress?.Report(new PlaceProgress(areas.Count, areas.Count));
    }
}
