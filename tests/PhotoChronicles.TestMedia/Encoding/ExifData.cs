namespace PhotoChronicles.TestMedia.Encoding;

/// <summary>EXIF fields to embed. Dates are raw text, so invalid values can be produced on purpose.</summary>
public sealed record ExifData
{
    public string? Make { get; init; }
    public string? Model { get; init; }
    public string? Original { get; init; }
    public string? Digitized { get; init; }
    public string? Modified { get; init; }

    /// <summary>UTC offset such as "+02:00".</summary>
    public string? Offset { get; init; }

    /// <summary>1 = upright, 6 = turn right to view.</summary>
    public ushort? Orientation { get; init; }

    public double? Latitude { get; init; }
    public double? Longitude { get; init; }
}
