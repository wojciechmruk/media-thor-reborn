using System.Globalization;

namespace PhotoChronicles.UI.Presentation;

public static class Formatting
{
    private static readonly CultureInfo Polish = CultureInfo.GetCultureInfo("pl-PL");

    private const double KiloByte = 1024;
    private const double MegaByte = KiloByte * 1024;
    private const double GigaByte = MegaByte * 1024;

    public static string Size(long bytes) => bytes switch
    {
        >= (long)GigaByte => string.Format(Polish, "{0:0.0} GB", bytes / GigaByte),
        >= (long)MegaByte => string.Format(Polish, "{0:0.0} MB", bytes / MegaByte),
        >= (long)KiloByte => string.Format(Polish, "{0:0.0} KB", bytes / KiloByte),
        _ => string.Format(Polish, "{0} B", bytes),
    };

    public static string DateAndTime(DateTimeOffset? value) =>
        value is { } date ? date.ToString("dd.MM.yyyy HH:mm", Polish) : "—";

    public static string Offset(TimeSpan offset)
    {
        if (offset == TimeSpan.Zero)
        {
            return "0";
        }

        var sign = offset < TimeSpan.Zero ? "−" : "+";
        return string.Format(Polish, "{0}{1:0.##} h", sign, Math.Abs(offset.TotalHours));
    }

    public static string Time(TimeOnly? value) =>
        value is { } time ? time.ToString("HH:mm", Polish) : string.Empty;

    public static string Day(DateOnly day) => day.ToString("dd.MM", Polish);
}
