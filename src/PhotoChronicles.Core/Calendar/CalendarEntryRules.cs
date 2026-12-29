using PhotoChronicles.Core.Models;

namespace PhotoChronicles.Core.Calendar;

public enum CalendarEntryProblem
{
    MissingName,
    EndBeforeStart,
}

public static class CalendarEntryRules
{
    /// <summary>Returns the first problem that prevents saving the entry, or null when it is valid.</summary>
    public static CalendarEntryProblem? Validate(CalendarEntry entry)
    {
        if (string.IsNullOrWhiteSpace(entry.Title) && string.IsNullOrWhiteSpace(entry.Location))
        {
            return CalendarEntryProblem.MissingName;
        }

        var endsBeforeStart = entry.LastDay < entry.FirstDay
            || (entry.LastDay == entry.FirstDay && entry.EndTime < entry.StartTime);

        return endsBeforeStart ? CalendarEntryProblem.EndBeforeStart : null;
    }
}
