namespace PhotoChronicles.Core.Metadata;

/// <summary>
/// Chooses the date a file was taken. The earliest plausible date wins, because copying and editing only move
/// dates forward. Dates less than a day from it describe the same moment in another time zone, so among them
/// the most reliable source is used.
/// </summary>
public static class DateSelector
{
    // Above 1904, where the QuickTime clock starts; in some zones that moment falls in 1903.
    private const int EarliestYear = 1905;
    private static readonly TimeSpan SameMoment = TimeSpan.FromDays(1);

    // Start dates of device and file system clocks: Unix (also seen from the west) and FAT.
    private static readonly HashSet<DateOnly> ResetClockDays =
        [new(1969, 12, 31), new(1970, 1, 1), new(1980, 1, 1)];

    /// <param name="now">Current local time; dates later than tomorrow come from a wrong clock.</param>
    public static DateCandidate? Select(IEnumerable<DateCandidate> candidates, DateTime now)
    {
        var plausible = candidates.Where(candidate => IsPlausible(candidate.Value, now)).ToList();

        // An event folder is usually named after its first day, so it must not pull later photos back to it.
        var own = plausible.Where(candidate => !IsFallback(candidate.Source)).ToList();
        var considered = own.Count > 0
            ? plausible.Where(candidate => candidate.Source != DateSource.FolderName).ToList()
            : plausible;
        if (considered.Count == 0)
        {
            return null;
        }

        var earliest = considered.Min(candidate => candidate.Value);
        return considered
            .Where(candidate => candidate.Value - earliest < SameMoment)
            .OrderBy(Rank)
            .ThenBy(candidate => candidate.Value)
            .First();
    }

    private static bool IsPlausible(DateTime value, DateTime now) =>
        value.Year >= EarliestYear
        && value <= now.AddDays(1)
        && !ResetClockDays.Contains(DateOnly.FromDateTime(value));

    private static bool IsFallback(DateSource source) =>
        source is DateSource.FolderName or DateSource.FileCreated or DateSource.FileModified;

    private static int Rank(DateCandidate candidate) => candidate switch
    {
        { Source: DateSource.ExifOriginal } => 0,
        { Source: DateSource.ExifDigitized } => 1,
        { Source: DateSource.ExifModified } => 2,
        { Source: DateSource.FileName, HasTime: true } => 3,
        { Source: DateSource.VideoCreated } => 4,
        { Source: DateSource.FileName } => 5,
        { Source: DateSource.FolderName } => 6,
        { Source: DateSource.FileModified } => 7,
        { Source: DateSource.FileCreated } => 8,
        _ => throw new ArgumentOutOfRangeException(nameof(candidate), candidate.Source, "Unknown date source"),
    };
}
