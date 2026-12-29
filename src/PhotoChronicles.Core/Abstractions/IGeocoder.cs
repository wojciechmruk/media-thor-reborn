using PhotoChronicles.Core.Models;
using PhotoChronicles.Core.Places;

namespace PhotoChronicles.Core.Abstractions;

/// <summary>Service that names a position.</summary>
public interface IGeocoder
{
    Task<KnownPlace> FindAsync(GeoPoint point, CancellationToken cancellationToken = default);
}
