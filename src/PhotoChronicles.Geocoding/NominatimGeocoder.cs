using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using PhotoChronicles.Core.Abstractions;
using PhotoChronicles.Core.Models;
using PhotoChronicles.Core.Places;

namespace PhotoChronicles.Geocoding;

/// <summary>
/// Names from OpenStreetMap. The usage policy allows one request per second, requires storing the answers
/// and forbids systematic queries: https://operations.osmfoundation.org/policies/nominatim/
/// </summary>
public sealed partial class NominatimGeocoder(HttpClient client, TimeProvider timeProvider) : IGeocoder
{
    private const string Source = "nominatim";

    // From the most to the least suitable. Districts and counties are a last resort.
    private static readonly string[] SettlementKeys = ["city", "town", "village", "hamlet"];
    private static readonly string[] AreaKeys = ["municipality", "city_district", "suburb", "county"];

    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(1.1);

    private readonly SemaphoreSlim _queue = new(1, 1);
    private long? _lastRequest;

    public async Task<KnownPlace> FindAsync(GeoPoint point, CancellationToken cancellationToken = default)
    {
        await _queue.WaitAsync(cancellationToken);
        try
        {
            if (_lastRequest is { } last && Interval - timeProvider.GetElapsedTime(last) is { Ticks: > 0 } wait)
            {
                await Task.Delay(wait, timeProvider, cancellationToken);
            }

            _lastRequest = timeProvider.GetTimestamp();

            // Lower zoom levels leave out the town in some countries, e.g. for Portlaoise and Kilkenny.
            var query = string.Create(
                CultureInfo.InvariantCulture,
                $"reverse?format=jsonv2&zoom=18&layer=address&lat={point.Latitude:F2}&lon={point.Longitude:F2}");
            var language = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
            var response = await client.GetFromJsonAsync<Response>($"{query}&accept-language={language},en", cancellationToken);
            var address = response?.Address ?? [];
            return new KnownPlace(point, FindName(address), address.GetValueOrDefault("country_code"), Source);
        }
        finally
        {
            _queue.Release();
        }
    }

    private static string? FindName(Dictionary<string, string> address) =>
        First(address, SettlementKeys)
        ?? address.Values.Where(value => District().IsMatch(value)).Select(Clean).FirstOrDefault()
        ?? First(address, AreaKeys);

    private static string? First(Dictionary<string, string> address, IEnumerable<string> keys) =>
        keys.Select(key => address.GetValueOrDefault(key)).OfType<string>().Select(Clean).FirstOrDefault();

    // "The Municipal District of Portlaoise", "gmina Krynica-Zdrój"
    private static string Clean(string name) => District().Replace(name, "");

    [GeneratedRegex("^((The )?(Metropolitan |Municipal |Borough )+District of |gmina |powiat )", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex District();

    private sealed record Response([property: JsonPropertyName("address")] Dictionary<string, string>? Address);
}
