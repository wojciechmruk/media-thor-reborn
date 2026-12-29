using PhotoChronicles.Core.Abstractions;
using PhotoChronicles.Core.Models;
using PhotoChronicles.Core.Places;

namespace PhotoChronicles.Data;

public sealed class SqlitePlaceRepository(Database database) : SqliteRepository(database), IPlaceRepository
{
    private const double KeyScale = 1000;

    public Task<IReadOnlyList<KnownPlace>> GetAsync(CancellationToken cancellationToken = default) =>
        QueryAsync(
            "SELECT latitude_e3, longitude_e3, place, country_code, provider FROM geocode_cache",
            reader => new KnownPlace(
                new GeoPoint(reader.Integer("latitude_e3") / KeyScale, reader.Integer("longitude_e3") / KeyScale),
                reader.TextOrNull("place"),
                reader.TextOrNull("country_code"),
                reader.Text("provider")),
            cancellationToken);

    public Task SaveAsync(KnownPlace place, CancellationToken cancellationToken = default) =>
        ExecuteAsync(
            """
            INSERT INTO geocode_cache (latitude_e3, longitude_e3, place, country_code, provider)
            VALUES ($latitude, $longitude, $place, $country, $provider)
            ON CONFLICT (latitude_e3, longitude_e3) DO UPDATE
            SET place = excluded.place, country_code = excluded.country_code, provider = excluded.provider,
                fetched_at = excluded.fetched_at
            """,
            cancellationToken,
            ("$latitude", ToKey(place.Point.Latitude)),
            ("$longitude", ToKey(place.Point.Longitude)),
            ("$place", place.Name),
            ("$country", place.CountryCode),
            ("$provider", place.Source));

    private static long ToKey(double degrees) => (long)Math.Round(degrees * KeyScale);
}
