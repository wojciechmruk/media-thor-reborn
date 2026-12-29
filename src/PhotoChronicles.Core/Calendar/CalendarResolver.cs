using PhotoChronicles.Core.Models;

namespace PhotoChronicles.Core.Calendar;

/// <param name="IsAmbiguous">Another event fits equally well, so the user should set times to split the day.</param>
public sealed record EventMatch(CalendarEntry Entry, bool IsAmbiguous);

/// <summary>Finds the event during which a file was made.</summary>
public static class CalendarResolver
{
    /// <summary>
    /// The most precise event wins: one with times before an all-day one, then the shorter one.
    /// Proposals are ignored until the user approves them.
    /// </summary>
    public static EventMatch? Resolve(DateTime date, IEnumerable<CalendarEntry> entries)
    {
        var best = entries
            .Where(entry => entry.Kind == CalendarEntryKind.Approved && Covers(entry, date))
            .GroupBy(Precision)
            .MinBy(group => group.Key)
            ?.ToList();

        return best is null ? null : new EventMatch(best[0], best.Count > 1);
    }

    private static (int AllDay, int Days) Precision(CalendarEntry entry) =>
        (entry.StartTime is null && entry.EndTime is null ? 1 : 0, entry.LastDay.DayNumber - entry.FirstDay.DayNumber);

    // Start time counts on the first day and end time on the last one. The end minute itself still belongs to the event.
    private static bool Covers(CalendarEntry entry, DateTime date)
    {
        var start = entry.FirstDay.ToDateTime(entry.StartTime ?? TimeOnly.MinValue);
        var end = entry.EndTime is { } endTime
            ? entry.LastDay.ToDateTime(endTime).AddMinutes(1)
            : entry.LastDay.AddDays(1).ToDateTime(TimeOnly.MinValue);
        return date >= start && date < end;
    }
}
