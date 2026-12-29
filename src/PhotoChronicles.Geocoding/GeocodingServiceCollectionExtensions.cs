using Microsoft.Extensions.DependencyInjection;
using PhotoChronicles.Core.Abstractions;

namespace PhotoChronicles.Geocoding;

public static class GeocodingServiceCollectionExtensions
{
    /// <summary>Another server with the same interface, for example your own.</summary>
    public const string ServerVariable = "PHOTOCHRONICLES_GEOCODER_URL";

    private const string DefaultServer = "https://nominatim.openstreetmap.org/";

    public static IServiceCollection AddPhotoChroniclesGeocoding(this IServiceCollection services) =>
        services.AddSingleton<IGeocoder>(provider =>
            new NominatimGeocoder(CreateClient(), provider.GetRequiredService<TimeProvider>()));

    private static HttpClient CreateClient()
    {
        var server = Environment.GetEnvironmentVariable(ServerVariable) is { Length: > 0 } custom ? custom : DefaultServer;
        var client = new HttpClient
        {
            BaseAddress = new Uri(server.TrimEnd('/') + "/"),
            Timeout = TimeSpan.FromSeconds(20),
        };

        // The service refuses anonymous programs. The name of the program is all it gets.
        client.DefaultRequestHeaders.UserAgent.ParseAdd("PhotoChronicles/0.1");
        return client;
    }
}
