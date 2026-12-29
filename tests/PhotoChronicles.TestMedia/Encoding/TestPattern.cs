namespace PhotoChronicles.TestMedia.Encoding;

/// <summary>Grey tiles that differ between files, so every generated picture is a valid, viewable image.</summary>
internal static class TestPattern
{
    public const int Width = 320;
    public const int Height = 240;
    public const int TileSize = 8;

    public static byte Shade(string seed, int column, int row)
    {
        var offset = seed.Sum(character => character);
        return (byte)(40 + (column * 3 + row * 5 + offset) % 176);
    }
}
