using System.Globalization;
using PhotoChronicles.Core.Metadata;

namespace PhotoChronicles.UI.Presentation;

public static class Formatting
{
    private const double KiloByte = 1024;
    private const double MegaByte = KiloByte * 1024;
    private const double GigaByte = MegaByte * 1024;

    public static string Size(long bytes) => bytes switch
    {
        >= (long)GigaByte => string.Format(CultureInfo.CurrentCulture, "{0:0.0} GB", bytes / GigaByte),
        >= (long)MegaByte => string.Format(CultureInfo.CurrentCulture, "{0:0.0} MB", bytes / MegaByte),
        >= (long)KiloByte => string.Format(CultureInfo.CurrentCulture, "{0:0.0} KB", bytes / KiloByte),
        _ => string.Format(CultureInfo.CurrentCulture, "{0} B", bytes),
    };

    public static string DateAndTime(DateTimeOffset? value) =>
        value is { } date ? date.ToString("dd.MM.yyyy HH:mm", CultureInfo.CurrentCulture) : "—";

    /// <summary>A date found in a file; without a time when only the day is known.</summary>
    public static string Candidate(DateCandidate date) =>
        date.Value.ToString(date.HasTime ? "dd.MM.yyyy HH:mm:ss" : "dd.MM.yyyy", CultureInfo.CurrentCulture);

    public static string Offset(TimeSpan offset)
    {
        if (offset == TimeSpan.Zero)
        {
            return "0";
        }

        var sign = offset < TimeSpan.Zero ? "−" : "+";
        return string.Format(CultureInfo.CurrentCulture, "{0}{1:0.##} h", sign, Math.Abs(offset.TotalHours));
    }

    public static string Time(TimeOnly? value) =>
        value is { } time ? time.ToString("HH:mm", CultureInfo.CurrentCulture) : string.Empty;

    public static string Day(DateOnly day) => day.ToString("dd.MM", CultureInfo.CurrentCulture);

    public static string FullDay(DateTimeOffset value) => FullDay(DateOnly.FromDateTime(value.DateTime));

    public static string FullDay(DateOnly day) => day.ToString("dd.MM.yyyy", CultureInfo.CurrentCulture);

    public static IEnumerable<string> WeekdaysFromMonday()
    {
        var culture = CultureInfo.CurrentCulture;
        var names = culture.DateTimeFormat.AbbreviatedDayNames;

        return Enumerable.Range(1, names.Length)
            .Select(day => culture.TextInfo.ToTitleCase(names[day % names.Length].TrimEnd('.')));
    }
}
