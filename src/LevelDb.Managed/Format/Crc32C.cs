#if NET
using System.Runtime.Intrinsics.X86;
#endif

namespace LevelDbManaged.Format;

internal static class Crc32C
{
    private const uint MaskDelta = 0xA282EAD8;
    private const uint ReflectedPolynomial = 0x82F63B78;

    private static readonly uint[] s_table = BuildTable();

    public static uint Compute(ReadOnlySpan<byte> data) => Extend(0, data);

    public static uint Extend(uint crc, ReadOnlySpan<byte> data)
    {
        uint state = ~crc;

#if NET
        if (Sse42.IsSupported)
        {
            foreach (byte value in data)
            {
                state = Sse42.Crc32(state, value);
            }

            return ~state;
        }
#endif

        foreach (byte value in data)
        {
            state = s_table[(state ^ value) & 0xFF] ^ (state >> 8);
        }

        return ~state;
    }

    public static uint Mask(uint crc) => ((crc >> 15) | (crc << 17)) + MaskDelta;

    public static uint Unmask(uint masked)
    {
        uint rotated = masked - MaskDelta;

        return (rotated >> 17) | (rotated << 15);
    }

    private static uint[] BuildTable()
    {
        uint[] table = new uint[256];

        for (uint index = 0; index < 256; index++)
        {
            uint entry = index;

            for (int bit = 0; bit < 8; bit++)
            {
                entry = (entry & 1) != 0 ? (entry >> 1) ^ ReflectedPolynomial : entry >> 1;
            }

            table[index] = entry;
        }

        return table;
    }
}
