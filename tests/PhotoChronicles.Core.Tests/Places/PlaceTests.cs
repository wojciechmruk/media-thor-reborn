using PhotoChronicles.Core.Abstractions;
using PhotoChronicles.Core.Models;
using PhotoChronicles.Core.Places;

namespace PhotoChronicles.Core.Tests.Places;

public sealed class PlaceTests
{
    private static readonly GeoPoint Warsaw = new(52.23, 21.01);

    [Theory]
    [InlineData(52.23, 21.01, true)]
    [InlineData(52.24, 21.02, true)]
    [InlineData(52.23, 21.05, false)]
    [InlineData(52.26, 21.01, false)]
    public void Find_KnowsTheAreaAroundAPlace(double latitude, double longitude, bool isKnown) =>
        Assert.Equal(isKnown, new PlaceBook([Place(Warsaw, "Warszawa")]).Find(new(latitude, longitude)) is not null);

    [Fact]
    public void Find_TwoPlaces_ReturnsTheCloserOne() =>
        Assert.Equal("B", new PlaceBook([Place(new(52.00, 21), "A"), Place(new(52.02, 21), "B")]).Find(new(52.015, 21))?.Name);

    [Fact]
    public void Find_AcrossTheDateLine_Works() =>
        Assert.NotNull(new PlaceBook([Place(new(-17, 180), "Fiji")]).Find(new(-17, -179.99)));

    [Fact]
    public void FindNewAreas_ManyPhotosFromOneArea_GiveOneBlurredPoint() =>
        Assert.Equal(
            [new GeoPoint(38.71, -9.14)],
            PlaceBook.FindNewAreas(
                [Place(Warsaw, "Warszawa")],
                [new(38.71234, -9.14321), new(38.7121, -9.1433), new(38.7189, -9.1390), new(52.2297, 21.0122)]));

    [Fact]
    public async Task FindAsync_ServiceBreaks_KeepsAnswersAndDoesNotRepeatThem()
    {
        var service = new FakeService { FailAt = 2 };
        var finder = new PlaceFinder(service, service);
        GeoPoint[] points = [new(10, 10), new(20, 20), new(30, 30)];

        await Assert.ThrowsAsync<HttpRequestException>(() => finder.FindAsync(points));
        service.FailAt = null;
        await finder.FindAsync(points);
        await finder.FindAsync(points);

        Assert.Equal([10, 20, 20, 30], service.Asked);
        Assert.Equal(3, service.Saved.Count);
    }

    private static KnownPlace Place(GeoPoint point, string name) => new(point, name, null, "test");

    private sealed class FakeService : IPlaceRepository, IGeocoder
    {
        public int? FailAt { get; set; }

        public List<double> Asked { get; } = [];

        public List<KnownPlace> Saved { get; } = [];

        public Task<KnownPlace> FindAsync(GeoPoint point, CancellationToken cancellationToken = default)
        {
            Asked.Add(point.Latitude);
            return Asked.Count == FailAt
                ? throw new HttpRequestException("offline")
                : Task.FromResult(new KnownPlace(point, null, null, "test"));
        }

        public Task<IReadOnlyList<KnownPlace>> GetAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<KnownPlace>>(Saved.ToList());

        public Task SaveAsync(KnownPlace place, CancellationToken cancellationToken = default)
        {
            Saved.Add(place);
            return Task.CompletedTask;
        }
    }
}
