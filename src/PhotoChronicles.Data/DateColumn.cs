using System.Globalization;

namespace PhotoChronicles.Data;

/// <summary>Text format of local dates in the database.</summary>
internal static class DateColumn
{
    public static string ToText(DateTime value) =>
        value.ToString("yyyy-MM-dd'T'HH:mm:ss", CultureInfo.InvariantCulture);
}
