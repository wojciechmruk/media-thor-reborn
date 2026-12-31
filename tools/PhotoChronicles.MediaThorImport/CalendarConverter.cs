using System.Text.RegularExpressions;
using PhotoChronicles.Core.Calendar;
using PhotoChronicles.Core.Models;

namespace PhotoChronicles.MediaThorImport;

/// <summary>
/// Turns old entries into calendar events. Old names were made from folder names, so they have no Polish letters,
/// repeat the place, and a trip is a series of identical days.
/// </summary>
public static partial class CalendarConverter
{
    /// <summary>Entries that say nothing except the date are left out.</summary>
    public static IReadOnlyList<CalendarEntry> Convert(IEnumerable<OldEvent> events)
    {
        var result = new List<CalendarEntry>();
        foreach (var entry in events.OrderBy(old => old.FirstDay).Select(Clean))
        {
            if (entry is { Title: "", Location: "", Note: null })
            {
                continue;
            }

            var previous = result.FindIndex(other => IsContinuation(other, entry));
            if (previous < 0)
            {
                result.Add(entry);
            }
            else
            {
                result[previous] = Join(result[previous], entry);
            }
        }

        return result;
    }

    private static CalendarEntry Clean(OldEvent old)
    {
        var location = old.Location.Trim();
        var description = old.Description.Trim();
        var fullName = GeneratedNumber().Replace(old.Name.Trim(), "");
        var title = DateOnly.TryParse(fullName, out _) ? "" : WithoutLocation(fullName, location);

        // The description is often the same name as typed by the user, with Polish letters.
        var isSameName = description.Length > 0 && (IsSame(description, title) || IsSame(description, old.Name) || IsSame(description, fullName));
        if (isSameName && title.Length > 0)
        {
            title = WithoutLocation(GeneratedNumber().Replace(description, ""), location);
        }

        return new CalendarEntry(
            0, old.FirstDay, old.LastDay, null, null, title, location,
            isSameName || description.Length == 0 ? null : description, CalendarEntryKind.Approved, 0);
    }

    /// <summary>"London Zoo" in London becomes "Zoo".</summary>
    private static string WithoutLocation(string name, string location)
    {
        if (location.Length == 0)
        {
            return name;
        }

        if (IsSame(name, location))
        {
            return "";
        }

        var words = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var count = location.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length;
        return words.Length > count && IsSame(string.Join(' ', words.Take(count)), location)
            ? Capitalized(string.Join(' ', words.Skip(count)))
            : name;
    }

    private static bool IsContinuation(CalendarEntry previous, CalendarEntry next) =>
        previous.LastDay.AddDays(1) == next.FirstDay
        && (IsSame(FullName(previous), FullName(next))
            || (IsSame(previous.Title, next.Title) && (previous.Location.Length == 0 || next.Location.Length == 0)));

    // The same trip may have its place in a separate field on one day and only in the name on another.
    private static string FullName(CalendarEntry entry) => EventNaming.DisplayName(entry.Location, entry.Title);

    private static CalendarEntry Join(CalendarEntry first, CalendarEntry next)
    {
        var notes = new[] { first.Note, next.Note }.OfType<string>().SelectMany(note => note.Split("; ")).Distinct().ToList();
        var named = first.Location.Length > 0 ? first : next;
        return first with
        {
            LastDay = next.LastDay,
            Title = named.Title,
            Location = named.Location,
            Note = notes.Count == 0 ? null : string.Join("; ", notes),
        };
    }

    // Compared the way folder names are, so case and Polish letters do not matter.
    private static bool IsSame(string one, string other) =>
        string.Equals(EventNaming.FolderText(one), EventNaming.FolderText(other), StringComparison.OrdinalIgnoreCase);

    private static string Capitalized(string text) => char.ToUpper(text[0]) + text[1..];

    // "10500508 Garden": a number that an old program put in front of the name.
    [GeneratedRegex("^[0-9]{8} ")]
    private static partial Regex GeneratedNumber();
}
