using PhotoChronicles.Core.Calendar;
using PhotoChronicles.Core.Models;

namespace PhotoChronicles.Core.Tests.Calendar;

public sealed class CalendarResolverTests
{
    private static readonly CalendarEntry Trip = Entry(1, 20, 24);
    private static readonly CalendarEntry Dinner = Entry(2, 22, 22, "18:00", "21:00");

    [Theory]
    [InlineData("2026-12-19T23:59:59", null)]
    [InlineData("2026-12-20T00:00:00", 1L)]
    [InlineData("2026-12-22T17:59:59", 1L)]
    [InlineData("2026-12-22T18:00:00", 2L)]
    [InlineData("2026-12-22T21:00:30", 2L)]
    [InlineData("2026-12-22T21:01:00", 1L)]
    [InlineData("2026-12-24T23:59:59", 1L)]
    [InlineData("2026-12-25T00:00:00", null)]
    public void Resolve_Date_PicksTheMostPreciseEvent(string date, long? expected)
    {
        var match = CalendarResolver.Resolve(DateTime.Parse(date), [Trip, Dinner]);

        Assert.Equal(expected, match?.Entry.Id);
        Assert.False(match?.IsAmbiguous ?? false);
    }

    [Fact]
    public void Resolve_TimesOfLongEvent_CountOnlyOnFirstAndLastDay()
    {
        var trip = Entry(1, 20, 22, "12:00", "10:00");

        Assert.Null(CalendarResolver.Resolve(new DateTime(2026, 12, 20, 11, 0, 0), [trip]));
        Assert.NotNull(CalendarResolver.Resolve(new DateTime(2026, 12, 21, 3, 0, 0), [trip]));
        Assert.Null(CalendarResolver.Resolve(new DateTime(2026, 12, 22, 11, 0, 0), [trip]));
    }

    [Fact]
    public void Resolve_TwoAllDayEvents_IsAmbiguous() =>
        Assert.True(CalendarResolver.Resolve(new DateTime(2026, 12, 22), [Entry(1, 22, 22), Entry(2, 22, 22)])?.IsAmbiguous);

    [Fact]
    public void Resolve_Proposal_IsIgnored() => Assert.Null(CalendarResolver.Resolve(
        new DateTime(2026, 12, 22), [Trip with { Kind = CalendarEntryKind.Proposal }]));

    private static CalendarEntry Entry(long id, int firstDay, int lastDay, string? start = null, string? end = null) => new(
        id, new DateOnly(2026, 12, firstDay), new DateOnly(2026, 12, lastDay),
        start is null ? null : TimeOnly.Parse(start), end is null ? null : TimeOnly.Parse(end),
        $"Event {id}", "", null, CalendarEntryKind.Approved, 0);
}
