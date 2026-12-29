using PhotoChronicles.Core.Models;

namespace PhotoChronicles.Core.Calendar;

/// <summary>Turns names of existing folders, e.g. "2026-03-08-Portlaoise-bowling", into event proposals.</summary>
public static class FolderEventFinder
{
    /// <summary>Returns new proposals only: events already in the calendar are left out.</summary>
    public static IReadOnlyList<CalendarEntry> Find(
        IEnumerable<string> filePaths,
        IReadOnlyCollection<CalendarEntry> existing)
    {
        return filePaths
            .Select(path => Path.GetDirectoryName(path))
            .Distinct()
            .SelectMany(Ancestors)
            .Select(Parse)
            .OfType<CalendarEntry>()
            .DistinctBy(Key)
            .ExceptBy(existing.Select(Key), Key)
            .OrderBy(entry => entry.FirstDay)
            .ToList();
    }

    private static (DateOnly, string) Key(CalendarEntry entry) =>
        (entry.FirstDay, EventNaming.DisplayName(entry.Location, entry.Title).ToUpperInvariant());

    private static IEnumerable<string> Ancestors(string? folder)
    {
        for (; folder is not null; folder = Path.GetDirectoryName(folder))
        {
            yield return Path.GetFileName(folder);
        }
    }

    private static CalendarEntry? Parse(string folderName) =>
        FolderNameParser.Parse(folderName) is { Name: { } name, FirstDay: { } first, LastDay: { } last }
            ? new CalendarEntry(0, first, last, null, null, name, string.Empty, null, CalendarEntryKind.Proposal, 0)
            : null;
}
