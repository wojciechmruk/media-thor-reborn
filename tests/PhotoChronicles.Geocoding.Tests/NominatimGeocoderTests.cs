using System.Net;
using PhotoChronicles.Core.Models;

namespace PhotoChronicles.Geocoding.Tests;

/// <summary>Answers copied from the service; the tests never use the internet.</summary>
public sealed class NominatimGeocoderTests
{
    [Theory]
    [InlineData("""{"suburb":"Śródmieście","city":"Warszawa","country_code":"pl"}""", "Warszawa")]
    [InlineData("""{"village":"Madalena","city":"Lizbona","country_code":"pt"}""", "Lizbona")]
    [InlineData("""{"hamlet":"Słotwiny","town":"Krynica-Zdrój","municipality":"gmina Krynica-Zdrój"}""", "Krynica-Zdrój")]
    [InlineData("""{"city":"The Municipal District of Kilkenny","county":"Kilkenny"}""", "Kilkenny")]
    [InlineData("""{"city_district":"Portlaoise Urban ED","region":"The Municipal District of Portlaoise","county":"Laois"}""", "Portlaoise")]
    [InlineData("""{"municipality":"gmina Iława","county":"powiat iławski"}""", "Iława")]
    [InlineData("""{"state":"Leinster"}""", null)]
    public async Task Find_Address_GivesTheTown(string address, string? expected) =>
        Assert.Equal(expected, (await Create(new($$"""{"address":{{address}}}""")).FindAsync(new(1, 2))).Name);

    [Fact]
    public async Task Find_Sea_HasNoName() =>
        Assert.Null((await Create(new("""{"error":"Unable to geocode"}""")).FindAsync(new(30, -40))).Name);

    [Fact]
    public async Task Find_SendsOnlyBlurredPositionInInvariantFormat()
    {
        var server = new FakeServer("{}");

        await Create(server).FindAsync(new GeoPoint(-22.97, -43.1));

        Assert.Contains("lat=-22.97&lon=-43.10&", server.LastQuery);
    }

    [Fact]
    public async Task Find_ServiceRefuses_Throws() =>
        await Assert.ThrowsAsync<HttpRequestException>(
            () => Create(new("{}", HttpStatusCode.TooManyRequests)).FindAsync(new(1, 2)));

    [Fact]
    public async Task Find_SecondRequest_WaitsForItsTurn()
    {
        var geocoder = Create(new("{}"));
        await geocoder.FindAsync(new(1, 2));
        using var cancellation = new CancellationTokenSource();

        var second = geocoder.FindAsync(new(3, 4), cancellation.Token);

        Assert.False(second.IsCompleted);
        await cancellation.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => second);
    }

    private static NominatimGeocoder Create(FakeServer server) =>
        new(new HttpClient(server) { BaseAddress = new Uri("http://localhost/") }, TimeProvider.System);

    private sealed class FakeServer(string answer, HttpStatusCode status = HttpStatusCode.OK) : HttpMessageHandler
    {
        public string LastQuery { get; private set; } = string.Empty;

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            LastQuery = request.RequestUri!.Query;
            return Task.FromResult(new HttpResponseMessage(status)
            {
                Content = new StringContent(answer, System.Text.Encoding.UTF8, "application/json"),
            });
        }
    }
}
