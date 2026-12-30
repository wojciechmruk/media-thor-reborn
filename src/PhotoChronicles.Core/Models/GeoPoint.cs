using System.Globalization;

namespace PhotoChronicles.Core.Models;

public readonly record struct GeoPoint(double Latitude, double Longitude)
{
    /// <summary>Returns null for impossible values and for 0,0, a point in the Atlantic written by devices without a signal.</summary>
    public static GeoPoint? FromDevice(double latitude, double longitude) =>
        Math.Abs(latitude) <= 90 && Math.Abs(longitude) <= 180 && (latitude, longitude) != (0, 0)
            ? new GeoPoint(latitude, longitude)
            : null;

    public override string ToString() =>
        string.Create(CultureInfo.InvariantCulture, $"{Latitude:F4}, {Longitude:F4}");
}
