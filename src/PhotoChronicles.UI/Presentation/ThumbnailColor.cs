using System.Globalization;

namespace PhotoChronicles.UI.Presentation;

/// <summary>Stable thumbnail color derived from the hash. The same file always gets the same color.</summary>
public static class ThumbnailColor
{
    public static string FromHash(string hash)
    {
        var seed = hash.Sum(character => (int)character);
        var hue = seed % 360;
        return string.Create(CultureInfo.InvariantCulture, $"hsl({hue} 28% 32%)");
    }
}
