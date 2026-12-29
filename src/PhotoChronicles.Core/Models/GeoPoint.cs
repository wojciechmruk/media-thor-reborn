using System.Globalization;

namespace PhotoChronicles.Core.Models;

public readonly record struct GeoPoint(double Latitude, double Longitude)
{
    public override string ToString() =>
        string.Create(CultureInfo.InvariantCulture, $"{Latitude:F4}, {Longitude:F4}");
}
