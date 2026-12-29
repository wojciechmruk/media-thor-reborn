using System.Collections;
using System.Globalization;
using System.Resources;
using System.Text.RegularExpressions;
using PhotoChronicles.Core.Calendar;
using PhotoChronicles.Core.Folders;
using PhotoChronicles.Core.Metadata;
using PhotoChronicles.Core.Models;
using PhotoChronicles.Core.Planning;
using PhotoChronicles.UI.Localization;
using PhotoChronicles.UI.Presentation;

namespace PhotoChronicles.UI.Tests;

public sealed class LocalizationTests
{
    private static readonly ResourceManager Resources = new(typeof(Strings));

    public static TheoryData<string> Translations => new(UiLanguage.Supported.Where(language => language != "pl"));

    [Theory]
    [MemberData(nameof(Translations))]
    public void Translation_HasSameKeysAndPlaceholdersAsPolish(string language)
    {
        var polish = Load(CultureInfo.InvariantCulture);
        var translated = Load(CultureInfo.GetCultureInfo(language));

        Assert.Equal(polish.Keys.Order(), translated.Keys.Order());
        Assert.All(polish, text => Assert.Equal(Placeholders(text.Value), Placeholders(translated[text.Key])));
    }

    [Fact]
    public void EveryEnumLabel_HasText()
    {
        var keys = Enum.GetValues<PlanFilter>().Select(filter => $"PlanFilter_{filter}")
            .Concat(Enum.GetValues<PlanStatus>().Select(status => StatusPresentation.For(status).LabelKey))
            .Concat(Enum.GetValues<DeviceCategory>().Select(DeviceCategoryPresentation.LabelKey))
            .Concat(Enum.GetValues<CalendarEntryProblem>().Select(problem => $"CalendarEntryProblem_{problem}"))
            .Concat(Enum.GetValues<DateSource>().Select(source => $"DateSource_{source}"))
            .Concat(Enum.GetValues<TargetLayout>().Select(layout => $"TargetLayout_{layout}"))
            .Concat(Enum.GetValues<FolderProblem>().Select(problem => $"FolderProblem_{problem}"))
            .Concat(Enum.GetValues<FolderRole>().SelectMany(role => new[] { $"{role}", $"{role}Folder" }));

        Assert.All(keys, key => Assert.NotNull(Resources.GetString(key, CultureInfo.InvariantCulture)));
    }

    [Theory]
    [InlineData("en", "en-IE")]
    [InlineData("PL", "pl-PL")]
    [InlineData("xx", "pl-PL")]
    [InlineData(null, "pl-PL")]
    public void Resolve_UnknownLanguage_FallsBackToPolish(string? language, string expected) =>
        Assert.Equal(expected, UiLanguage.Resolve(language).Name);

    // tryParents: false, so a missing translation is not hidden by the Polish fallback.
    private static Dictionary<string, string> Load(CultureInfo culture) =>
        Resources.GetResourceSet(culture, createIfNotExists: true, tryParents: false)!
            .Cast<DictionaryEntry>()
            .ToDictionary(entry => (string)entry.Key, entry => (string)entry.Value!);

    private static IEnumerable<string> Placeholders(string text) =>
        Regex.Matches(text, @"\{\d+\}").Select(match => match.Value).Order();
}
