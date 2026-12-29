using PhotoChronicles.Core.Calendar;
using PhotoChronicles.Core.Models;

namespace PhotoChronicles.Core.Tests.Calendar;

public class CalendarMonthTests
{
    [Fact]
    public void Build_AlwaysReturnsSixWeeksStartingOnMonday()
    {
        var days = CalendarMonth.Build(new DateOnly(2026, 12, 1), []);

        Assert.Equal(CalendarMonth.CellCount, days.Count);
        Assert.Equal(DayOfWeek.Monday, days[0].Date.DayOfWeek);
        Assert.Equal(new DateOnly(2026, 11, 30), days[0].Date);
    }

    [Fact]
    public void Build_MarksOnlyDaysOfTheMonthAsInMonth()
    {
        var days = CalendarMonth.Build(new DateOnly(2026, 12, 1), []);

        Assert.Equal(31, days.Count(day => day.IsInMonth));
        Assert.All(days.Where(day => day.Date.Month != 12), day => Assert.False(day.IsInMonth));
    }

    [Fact]
    public void Build_PlacesMultiDayEntryOnEveryCoveredDay_AndFlagsContinuations()
    {
        var holiday = Entry(new DateOnly(2026, 12, 20), new DateOnly(2026, 12, 24), "Święta");

        var days = CalendarMonth.Build(new DateOnly(2026, 12, 1), [holiday]);

        var covered = days.Where(day => day.Events.Count > 0).ToList();
        Assert.Equal(5, covered.Count);
        Assert.False(covered[0].Events[0].IsContinuation);
        Assert.All(covered.Skip(1), day => Assert.True(day.Events[0].IsContinuation));
    }

    [Fact]
    public void Build_OrdersEventsOfTheSameDayByStartTime()
    {
        var afternoon = Entry(new DateOnly(2026, 12, 27), new DateOnly(2026, 12, 27), "Gozo", new TimeOnly(13, 30));
        var morning = Entry(new DateOnly(2026, 12, 27), new DateOnly(2026, 12, 27), "Malta", new TimeOnly(8, 0));

        var day = CalendarMonth.Build(new DateOnly(2026, 12, 1), [afternoon, morning])
            .Single(d => d.Date == new DateOnly(2026, 12, 27));

        Assert.Equal(["Malta", "Gozo"], day.Events.Select(e => e.Entry.Title));
    }

    private static CalendarEntry Entry(DateOnly first, DateOnly last, string title, TimeOnly? start = null) =>
        new(0, first, last, start, null, title, string.Empty, null, CalendarEntryKind.Approved, 0);
}
