using System.Globalization;

namespace PhotoChronicles.UI.Localization;

/// <summary>Selects the UI language and the matching number and date formats for the whole process.</summary>
public static class UiLanguage
{
    public const string EnvironmentVariable = "PHOTOCHRONICLES_LANGUAGE";

    // en-IE rather than en-US: weeks and dates follow European conventions.
    private static readonly IReadOnlyDictionary<string, string> CultureNames =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["pl"] = "pl-PL",
            ["en"] = "en-IE",
        };

    public static IEnumerable<string> Supported => CultureNames.Keys;

    /// <summary>Returns the culture for a language code; unknown or missing codes fall back to Polish.</summary>
    public static CultureInfo Resolve(string? language) =>
        CultureInfo.GetCultureInfo(CultureNames.GetValueOrDefault(language ?? string.Empty, "pl-PL"));

    /// <summary>Call once at startup, before the UI is rendered. The environment variable wins over the saved choice.</summary>
    public static void Apply(string? savedLanguage)
    {
        var culture = Resolve(
            Environment.GetEnvironmentVariable(EnvironmentVariable) is { Length: > 0 } forced ? forced : savedLanguage);

        CultureInfo.DefaultThreadCurrentCulture = culture;
        CultureInfo.DefaultThreadCurrentUICulture = culture;
        CultureInfo.CurrentCulture = culture;
        CultureInfo.CurrentUICulture = culture;
    }
}
