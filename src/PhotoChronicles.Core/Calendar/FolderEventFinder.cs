using System.Globalization;
using System.Text.RegularExpressions;
using PhotoChronicles.Core.Models;

namespace PhotoChronicles.Core.Calendar;

/// <summary>Turns names of existing folders, e.g. "2026-03-08-Portlaoise-bowling", into event proposals.</summary>
public static partial class FolderEventFinder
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

    private static CalendarEntry? Parse(string folderName)
    {
        var match = NamePattern().Match(folderName);
        if (!match.Success || ParseDay(match.Groups["first"].Value) is not { } first)
        {
            return null;
        }

        // The end may be a full date or only a day: 2026-12-20_24_Christmas.
        var end = match.Groups["last"].Value;
        var last = end.Length switch
        {
            0 => first,
            2 => ParseDay(match.Groups["first"].Value[..8] + end),
            _ => ParseDay(end),
        };
        if (last is null || last < first)
        {
            return null;
        }

        var words = match.Groups["name"].Value.Split(['-', '_', ' '], StringSplitOptions.RemoveEmptyEntries);
        var name = string.Join(' ', words);
        return new CalendarEntry(
            0, first, last.Value, null, null, char.ToUpper(name[0], CultureInfo.CurrentCulture) + name[1..],
            string.Empty, null, CalendarEntryKind.Proposal, 0);
    }

    private static DateOnly? ParseDay(string text) =>
        DateOnly.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day)
            ? day
            : null;

    // The name needs a letter, otherwise "2026-03-08-02" would become an event called "02".
    [GeneratedRegex(
        @"^(?<first>[0-9]{4}-[0-9]{2}-[0-9]{2})(_(?<last>[0-9]{2}|[0-9]{4}-[0-9]{2}-[0-9]{2})(?=[-_ ]))?[-_ ]+(?<name>(?=.*\p{L})[^-_ ].*)$")]
    private static partial Regex NamePattern();
}
