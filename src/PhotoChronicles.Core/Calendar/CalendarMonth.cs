using PhotoChronicles.Core.Models;

namespace PhotoChronicles.Core.Calendar;

/// <summary>Builds a month grid (weeks start on Monday, 6 rows) from calendar entries.</summary>
public static class CalendarMonth
{
    public const int CellCount = 42;

    public static IReadOnlyList<CalendarDay> Build(DateOnly anyDayInMonth, IEnumerable<CalendarEntry> entries)
    {
        var firstOfMonth = new DateOnly(anyDayInMonth.Year, anyDayInMonth.Month, 1);
        var gridStart = GridStart(firstOfMonth);
        var allEntries = entries.ToList();

        return Enumerable.Range(0, CellCount)
            .Select(offset => gridStart.AddDays(offset))
            .Select(day => new CalendarDay(
                day,
                day.Year == firstOfMonth.Year && day.Month == firstOfMonth.Month,
                EventsOn(day, allEntries)))
            .ToList();
    }

    /// <summary>First visible day: the Monday on or before the first day of the month.</summary>
    public static DateOnly GridStart(DateOnly anyDayInMonth)
    {
        var firstOfMonth = new DateOnly(anyDayInMonth.Year, anyDayInMonth.Month, 1);
        return firstOfMonth.AddDays(-(((int)firstOfMonth.DayOfWeek + 6) % 7));
    }

    private static IReadOnlyList<CalendarDayEvent> EventsOn(DateOnly day, IEnumerable<CalendarEntry> entries) =>
        entries
            .Where(entry => entry.FirstDay <= day && day <= entry.LastDay)
            .OrderBy(entry => entry.StartTime ?? TimeOnly.MinValue)
            .Select(entry => new CalendarDayEvent(entry, IsContinuation: day != entry.FirstDay))
            .ToList();
}
