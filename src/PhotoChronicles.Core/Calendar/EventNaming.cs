using System.Globalization;
using System.Text;
using PhotoChronicles.Core.Models;

namespace PhotoChronicles.Core.Calendar;

/// <summary>Names of events shown to the user and used for target folders.</summary>
public static class EventNaming
{
    /// <summary>For example "Portlaoise · Zawody BJJ".</summary>
    public static string DisplayName(string? location, string? title) =>
        string.Join(" · ", NameParts(location, title));

    /// <summary>For example "2026/12/2026-12-05_Portlaoise_Zawody_BJJ/".</summary>
    public static string Folder(CalendarEntry entry) =>
        Folder(entry.FirstDay, entry.LastDay, NameParts(entry.Location, entry.Title));

    /// <summary>Folder of a period; without names for example "2026/12/2026-12-05/".</summary>
    public static string Folder(DateOnly first, DateOnly last, params IEnumerable<string> names)
    {
        var parts = names.Select(FolderText).Where(part => part.Length > 0);
        var name = string.Join('_', parts.Prepend(DateRange(first, last)));

        return string.Create(CultureInfo.InvariantCulture, $"{first:yyyy}/{first:MM}/{name}/");
    }

    /// <summary>Plain ASCII-like text, safe as a folder name on Windows, Linux and network shares alike.</summary>
    public static string FolderText(string text)
    {
        var result = new StringBuilder(text.Length);
        foreach (var character in text.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            if (char.IsLetterOrDigit(character) || character == '-')
            {
                // These letters have no decomposed form, so normalization leaves them unchanged.
                result.Append(character switch { 'ł' => 'l', 'Ł' => 'L', 'ħ' => 'h', 'Ħ' => 'H', _ => character });
            }
            else if (result.Length > 0 && result[^1] != '_')
            {
                result.Append('_');
            }
        }

        return result.ToString().Trim('_');
    }

    private static IEnumerable<string> NameParts(string? location, string? title) =>
        new[] { location, title }
            .Where(part => !string.IsNullOrWhiteSpace(part))
            .Select(part => part!.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase);

    private static string DateRange(DateOnly first, DateOnly last)
    {
        var start = first.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        if (first == last)
        {
            return start;
        }

        var sameMonth = first.Year == last.Year && first.Month == last.Month;
        return $"{start}_{last.ToString(sameMonth ? "dd" : "yyyy-MM-dd", CultureInfo.InvariantCulture)}";
    }
}
