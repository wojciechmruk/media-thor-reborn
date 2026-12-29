using System.Globalization;
using System.Text.RegularExpressions;

namespace PhotoChronicles.Core.Metadata;

/// <summary>Finds dates in file and folder names, e.g. IMG_20250728_091643, 2025-07-28 dinner.</summary>
public static partial class DateText
{
    /// <summary>Returns the first valid date in the text, or null.</summary>
    public static (DateTime Value, bool HasTime)? Find(string text)
    {
        foreach (Match match in DatePattern().Matches(text))
        {
            var day = match.Groups["year"].Value + match.Groups["month"].Value + match.Groups["day"].Value;
            var time = match.Groups["hour"].Value + match.Groups["minute"].Value + match.Groups["second"].Value;
            if (time.Length > 0 && TryParse(day + time, "yyyyMMddHHmmss", out var moment))
            {
                return (moment, true);
            }

            if (TryParse(day, "yyyyMMdd", out var date))
            {
                return (date, false);
            }
        }

        return null;
    }

    /// <summary>Replaces every date and time with a space.</summary>
    public static string Remove(string text) => DatePattern().Replace(text, " ");

    private static bool TryParse(string text, string format, out DateTime value) =>
        DateTime.TryParseExact(text, format, CultureInfo.InvariantCulture, DateTimeStyles.None, out value);

    // The time may be followed by milliseconds. Digits right before or after mean an ordinary number.
    [GeneratedRegex(
        """
        (?<![0-9])(?<year>(19|20)[0-9]{2})(?<s>[-_.]?)(?<month>[0-9]{2})\k<s>(?<day>[0-9]{2})
        (
            ([-_.T]|\ (at\ )?)(?<hour>[0-9]{2})(?<t>[-_.:]?)(?<minute>[0-9]{2})\k<t>(?<second>[0-9]{2})
            ([0-9]{3})?(?![0-9])
        )?
        (?![0-9])
        """,
        RegexOptions.IgnorePatternWhitespace | RegexOptions.CultureInvariant)]
    private static partial Regex DatePattern();
}
