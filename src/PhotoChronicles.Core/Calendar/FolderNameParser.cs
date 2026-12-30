using System.Globalization;
using System.Text.RegularExpressions;
using PhotoChronicles.Core.Metadata;

namespace PhotoChronicles.Core.Calendar;

/// <param name="Name">Readable name, or null when the folder is called "dfe", "02" or "DCIM".</param>
/// <param name="FirstDay">Start of the period given in the folder name.</param>
public sealed record ParsedFolderName(string? Name, DateOnly? FirstDay, DateOnly? LastDay);

/// <summary>Finds what people meant in folder names: "2026-03-08-Portlaoise-bowling", "02 wakacje_nad_morzem".</summary>
public static partial class FolderNameParser
{
    private const int LongestConsonantRun = 5;

    // Compared without diacritics and letter case. A name made only of these words says nothing about the event.
    private static readonly HashSet<string> GenericWords = new(
        """
        photo photos picture pictures pics image images img video videos movie movies film films clip clips media
        file files folder folders new old my camera phone mobile tablet drone card disk drive usb dcim misc other
        import imported export exported backup copy copies duplicate duplicates original originals organized sorted
        unsorted review download downloads desktop documents sent received screenshot screenshots untitled temp tmp
        test tests data archive all from the source sources
        target fotos album albums home user users upload uploads auto move nas synology screenrecorder recording recordings
        day part panorama burst hero black to be checked check sort of and in
        zdjecie zdjecia zdjec foto fotka fotki fotografie obraz obrazy wideo filmy filmow filmiki plik pliki plikow
        nowy nowa nowe stary stara stare moje moj aparat aparatu kamera kamery telefon telefonu komorka komorki dron
        drona karta karty dysk dysku kopia kopie zapasowa duplikaty oryginal oryginaly uporzadkowane posortowane
        nieposortowane weryfikacji inne rozne pobrane pulpit dokumenty zrzut zrzuty ekranu bez nazwy archiwum
        dzien czesc ulozenia posortowania sprawdzenia przejrzenia usuniecia usuwac do z ze i a w
        wszystko wszystkie testy testowe
        android iphone apple samsung xiaomi huawei pixel gopro dji nikon canon sony whatsapp telegram messenger
        signal viber facebook instagram google onedrive dropbox icloud
        january february march april may june july august september october november december
        styczen luty marzec kwiecien maj czerwiec lipiec sierpien wrzesien pazdziernik listopad grudzien
        asdf asdfg asdfgh qwer qwert qwerty zxcv zxcvb
        """.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    public static ParsedFolderName Parse(string folderName)
    {
        // Folders made by cameras: 100APPLE, 101MSDCF, 100GOPRO.
        if (CameraFolder().IsMatch(folderName))
        {
            return new ParsedFolderName(null, null, null);
        }

        var (first, last, text) = ReadPeriod(folderName);
        text = CopySuffix().Replace(text, "");
        text = MonthAndYear().Replace(DateText.Remove(text), " ");
        text = LeadingNumbers().Replace(text, "");

        var words = text.Split(['-', '_', ' ', '.', ','], StringSplitOptions.RemoveEmptyEntries);
        var telling = words.Where(word => !IsGeneric(word));

        // A date in front means that somebody named the folder on purpose, so even "2025-07-28 BJJ" is fine.
        var isNamed = first is null ? telling.Any(IsReadable) : telling.Any(word => word.Any(char.IsLetter));
        return new ParsedFolderName(isNamed ? Capitalize(string.Join(' ', words)) : null, first, last);
    }

    private static (DateOnly? First, DateOnly? Last, string Text) ReadPeriod(string text)
    {
        var match = Period().Match(text);
        if (match.Success && ParseDay(match.Groups["first"].Value) is { } first)
        {
            // The end may be a full date or only a day: 2026-12-20_24_Christmas.
            var end = match.Groups["last"].Value;
            var last = ParseDay(end.Length == 2 ? match.Groups["first"].Value[..8] + end : end);
            if (last >= first)
            {
                return (first, last, text[match.Length..]);
            }
        }

        var day = DateText.Find(text) is { } found ? DateOnly.FromDateTime(found.Value) : (DateOnly?)null;
        return (day, day, text);
    }

    private static DateOnly? ParseDay(string text) =>
        DateOnly.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day)
            ? day
            : null;

    /// <summary>Rejects random typing such as "dfe", "sdfgh" or "a91f3c07", but accepts "Hel" and "Pszczyna".</summary>
    private static bool IsReadable(string word)
    {
        var letters = Simplify(word);
        if (letters.Length < 3 || !letters.All(char.IsLetter) || letters.Distinct().Count() < 2)
        {
            return false;
        }

        // Vowels are known only for the Latin alphabet.
        if (!letters.All(char.IsAsciiLetter))
        {
            return true;
        }

        var hasVowel = letters.Any(IsVowel);
        return letters.Length == 3
            ? hasVowel && char.IsUpper(word[0]) && !word.All(char.IsUpper)
            : hasVowel && letters.Split(['a', 'e', 'i', 'o', 'u', 'y']).Max(run => run.Length) <= LongestConsonantRun;
    }

    // Phones number their folders: panorama1, HERO11.
    private static bool IsGeneric(string word) => GenericWords.Contains(Simplify(word).TrimEnd('0', '1', '2', '3', '4', '5', '6', '7', '8', '9'));

    private static bool IsVowel(char letter) => "aeiouy".Contains(letter);

    private static string Simplify(string word) => EventNaming.FolderText(word).ToLowerInvariant();

    private static string Capitalize(string text) => char.ToUpper(text[0], CultureInfo.CurrentCulture) + text[1..];

    [GeneratedRegex("^[1-9][0-9]{2}[0-9A-Z_]{5}$")]
    private static partial Regex CameraFolder();

    [GeneratedRegex("^(?<first>[0-9]{4}-[0-9]{2}-[0-9]{2})_(?<last>[0-9]{2}|[0-9]{4}-[0-9]{2}-[0-9]{2})(?=[-_ ]|$)")]
    private static partial Regex Period();

    [GeneratedRegex(@"([-_ ]+(kopia|copy)|[-_ ]*\([0-9]+\))+$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex CopySuffix();

    // The target folder already has the year and the month: "Wakacje 2025", "2026-12 Malta", "12.2026 Malta".
    [GeneratedRegex(
        "(?<![0-9])((0?[1-9]|1[0-2])[-_.])?(19|20)[0-9]{2}([-_.](0[1-9]|1[0-2])(?![0-9]))?(?![0-9])")]
    private static partial Regex MonthAndYear();

    // Ordering numbers go away: "02 Malta", "13-40-Trip". A single number may matter: "18 urodziny".
    [GeneratedRegex("^[-_. ]*([0-9]+[-_. ]+){2,}|^[-_. ]*0[0-9]*[-_. ]+")]
    private static partial Regex LeadingNumbers();
}
