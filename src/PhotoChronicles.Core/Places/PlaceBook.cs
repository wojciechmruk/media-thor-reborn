using PhotoChronicles.Core.Models;

namespace PhotoChronicles.Core.Places;

/// <param name="Point">Rounded position the name was asked for.</param>
/// <param name="Name">Null when nothing is there, for example at sea.</param>
/// <param name="Source">Service that gave the name, or <see cref="ManualSource"/>.</param>
public sealed record KnownPlace(GeoPoint Point, string? Name, string? CountryCode, string Source)
{
    public const string ManualSource = "manual";
}

/// <summary>Places met so far. A position close to one of them never needs the internet again.</summary>
public sealed class PlaceBook(IEnumerable<KnownPlace> places)
{
    private const double RadiusKm = 2;
    private const double KmPerDegree = 111.2;

    private readonly List<KnownPlace> _places = [.. places];

    /// <summary>Returns the closest known place in the area, or null when the area is new.</summary>
    public KnownPlace? Find(GeoPoint point) =>
        _places
            .Select(place => (Place: place, Distance: DistanceKm(place.Point, point)))
            .Where(item => item.Distance <= RadiusKm)
            .OrderBy(item => item.Distance)
            .Select(item => item.Place)
            .FirstOrDefault();

    public void Add(KnownPlace place) => _places.Add(place);

    /// <summary>Position sent to the service: rounded to about 1 km, so it does not point at a house.</summary>
    public static GeoPoint Blur(GeoPoint point) =>
        new(Math.Round(point.Latitude, 2), Math.Round(point.Longitude, 2));

    /// <summary>Returns one blurred position for every area that is not known yet.</summary>
    public static IReadOnlyList<GeoPoint> FindNewAreas(IEnumerable<KnownPlace> known, IEnumerable<GeoPoint> points)
    {
        var book = new PlaceBook(known);
        var areas = new List<GeoPoint>();
        foreach (var point in points.Select(Blur).Distinct())
        {
            if (book.Find(point) is null)
            {
                areas.Add(point);
                book.Add(new KnownPlace(point, null, null, string.Empty));
            }
        }

        return areas;
    }

    // Flat approximation; exact enough for a few kilometres.
    private static double DistanceKm(GeoPoint a, GeoPoint b)
    {
        var longitude = Math.Abs(a.Longitude - b.Longitude);
        var x = Math.Min(longitude, 360 - longitude) * Math.Cos((a.Latitude + b.Latitude) / 2 * Math.PI / 180);
        return KmPerDegree * Math.Sqrt(x * x + (a.Latitude - b.Latitude) * (a.Latitude - b.Latitude));
    }
}
