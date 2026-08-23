namespace LevelDbManaged.Format;

internal static class Varint
{
    public static uint ReadUInt32(ReadOnlySpan<byte> data, ref int offset)
    {
        ulong value = ReadUInt64(data, ref offset);
        if (value > uint.MaxValue) throw new InvalidDataException("Varint32 value exceeds 32 bits.");

        return (uint)value;
    }

    public static ulong ReadUInt64(ReadOnlySpan<byte> data, ref int offset)
    {
        ulong result = 0;

        for (int shift = 0; shift <= 63; shift += 7)
        {
            if (offset >= data.Length) throw new InvalidDataException("Varint extends past the end of the data.");

            byte current = data[offset];
            offset++;
            result |= (ulong)(current & 0x7F) << shift;

            if ((current & 0x80) == 0)
            {
                return result;
            }
        }

        throw new InvalidDataException("Varint is longer than 10 bytes.");
    }

    public static void WriteUInt32(List<byte> buffer, uint value) => WriteUInt64(buffer, value);

    public static void WriteUInt64(List<byte> buffer, ulong value)
    {
        while (value >= 0x80)
        {
            buffer.Add((byte)(value | 0x80));
            value >>= 7;
        }

        buffer.Add((byte)value);
    }
}
