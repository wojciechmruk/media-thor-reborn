using System.Buffers.Binary;

namespace PhotoChronicles.TestMedia.Encoding;

/// <summary>Builds a little-endian TIFF block with the EXIF and GPS directories.</summary>
public static class ExifEncoder
{
    private const int HeaderSize = 8;
    private const uint SecondsPrecision = 10_000;

    private enum FieldType : ushort
    {
        Ascii = 2,
        Short = 3,
        Long = 4,
        Rational = 5,
    }

    private sealed record Field(ushort Tag, FieldType Type, uint Count, byte[] Value);

    public static byte[] Encode(ExifData exif, int width, int height)
    {
        var exifFields = Present(
            Text(0x9003, exif.Original),
            Text(0x9004, exif.Digitized),
            Text(0x9010, exif.Modified is null ? null : exif.Offset),
            Text(0x9011, exif.Original is null ? null : exif.Offset),
            Text(0x9012, exif.Digitized is null ? null : exif.Offset),
            Number(0xA002, (uint)width),
            Number(0xA003, (uint)height));
        var gpsFields = Present(
            Text(0x0001, Reference(exif.Latitude, 'N', 'S')),
            Coordinate(0x0002, exif.Latitude),
            Text(0x0003, Reference(exif.Longitude, 'E', 'W')),
            Coordinate(0x0004, exif.Longitude));

        // The main directory has the same size whatever the pointers contain.
        var exifStart = HeaderSize + SizeOf(MainFields(exif, 0, 0, gpsFields.Count > 0));
        var gpsStart = exifStart + SizeOf(exifFields);
        var mainFields = MainFields(exif, exifStart, gpsStart, gpsFields.Count > 0);

        return
        [
            .. "II*\0"u8, .. UInt32(HeaderSize),
            .. Directory(mainFields, HeaderSize),
            .. Directory(exifFields, exifStart),
            .. gpsFields.Count > 0 ? Directory(gpsFields, gpsStart) : [],
        ];
    }

    /// <summary>A block whose first directory lies far outside of the data.</summary>
    public static byte[] EncodeCorrupted() => [.. "II*\0"u8, .. UInt32(0x7FFFFF00), .. new byte[32]];

    private static List<Field> MainFields(ExifData exif, int exifStart, int gpsStart, bool hasGps) => Present(
        Text(0x010F, exif.Make),
        Text(0x0110, exif.Model),
        exif.Orientation is { } orientation ? new Field(0x0112, FieldType.Short, 1, UInt16(orientation)) : null,
        Text(0x0132, exif.Modified),
        Number(0x8769, (uint)exifStart),
        hasGps ? Number(0x8825, (uint)gpsStart) : null);

    private static List<Field> Present(params Field?[] fields) => fields.OfType<Field>().ToList();

    private static Field? Text(ushort tag, string? value)
    {
        if (value is null)
        {
            return null;
        }

        byte[] bytes = [.. System.Text.Encoding.ASCII.GetBytes(value), 0];
        return new Field(tag, FieldType.Ascii, (uint)bytes.Length, bytes);
    }

    private static Field Number(ushort tag, uint value) => new(tag, FieldType.Long, 1, UInt32(value));

    private static string? Reference(double? value, char positive, char negative) =>
        value is null ? null : (value < 0 ? negative : positive).ToString();

    private static Field? Coordinate(ushort tag, double? value)
    {
        if (value is null)
        {
            return null;
        }

        var total = (ulong)Math.Round(Math.Abs(value.Value) * 3600 * SecondsPrecision);
        var seconds = (uint)(total % (60 * SecondsPrecision));
        var minutes = (uint)(total / (60 * SecondsPrecision) % 60);
        var degrees = (uint)(total / (3600 * SecondsPrecision));
        return new Field(tag, FieldType.Rational, 3,
        [
            .. UInt32(degrees), .. UInt32(1),
            .. UInt32(minutes), .. UInt32(1),
            .. UInt32(seconds), .. UInt32(SecondsPrecision),
        ]);
    }

    private static int SizeOf(List<Field> fields) =>
        2 + fields.Count * 12 + 4 + fields.Where(IsExternal).Sum(field => Padded(field.Value).Length);

    private static byte[] Directory(List<Field> fields, int start)
    {
        var entries = new List<byte>(UInt16((ushort)fields.Count));
        var external = new List<byte>();
        var externalStart = start + 2 + fields.Count * 12 + 4;
        foreach (var field in fields)
        {
            entries.AddRange([.. UInt16(field.Tag), .. UInt16((ushort)field.Type), .. UInt32(field.Count)]);
            if (IsExternal(field))
            {
                entries.AddRange(UInt32((uint)(externalStart + external.Count)));
                external.AddRange(Padded(field.Value));
            }
            else
            {
                entries.AddRange([.. field.Value, .. new byte[4 - field.Value.Length]]);
            }
        }

        return [.. entries, .. UInt32(0), .. external];
    }

    private static bool IsExternal(Field field) => field.Value.Length > 4;

    private static byte[] Padded(byte[] value) => value.Length % 2 == 0 ? value : [.. value, 0];

    private static byte[] UInt16(ushort value)
    {
        var bytes = new byte[2];
        BinaryPrimitives.WriteUInt16LittleEndian(bytes, value);
        return bytes;
    }

    private static byte[] UInt32(uint value)
    {
        var bytes = new byte[4];
        BinaryPrimitives.WriteUInt32LittleEndian(bytes, value);
        return bytes;
    }
}
