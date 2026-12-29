using System.Globalization;

namespace PhotoChronicles.UI.Presentation;

/// <summary>Stabilny kolor miniatury wyliczany z hasha. Ten sam plik zawsze dostaje ten sam kolor.</summary>
public static class ThumbnailColor
{
    public static string FromHash(string hash)
    {
        var seed = hash.Sum(character => (int)character);
        var hue = seed % 360;
        return string.Create(CultureInfo.InvariantCulture, $"hsl({hue} 28% 32%)");
    }
}
