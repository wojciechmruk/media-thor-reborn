using System.Buffers.Binary;

namespace PhotoChronicles.TestMedia.Encoding;

/// <summary>Byte order used by JPEG, PNG and MP4.</summary>
internal static class BigEndian
{
    public static byte[] UInt16(int value)
    {
        var bytes = new byte[2];
        BinaryPrimitives.WriteUInt16BigEndian(bytes, checked((ushort)value));
        return bytes;
    }

    public static byte[] UInt32(uint value)
    {
        var bytes = new byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(bytes, value);
        return bytes;
    }
}
