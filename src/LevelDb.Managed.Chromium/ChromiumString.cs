using System.Runtime.InteropServices;
using System.Text;

namespace LevelDbManaged.Chromium;

internal static class ChromiumString
{
    private const byte Utf16Prefix = 0;
    private const byte Latin1Prefix = 1;

    public static string Decode(ReadOnlySpan<byte> data)
    {
        if (data.IsEmpty) throw new InvalidDataException("Chromium string is empty - missing its encoding prefix byte.");

        byte prefix = data[0];
        ReadOnlySpan<byte> payload = data[1..];

        if (prefix == Latin1Prefix) return EncodingCompat.Latin1.GetString(payload);

        if (prefix != Utf16Prefix) throw new InvalidDataException($"Unknown Chromium string encoding prefix {prefix}.");

        // Raw UTF-16 code-unit copy rather than Encoding.Unicode.GetString: Chromium local storage values may
        // legally contain lone surrogates, which Encoding.Unicode replaces with U+FFFD in both directions.
        if (payload.Length % 2 != 0) throw new InvalidDataException($"UTF-16 Chromium string payload has odd length {payload.Length}.");

        ReadOnlySpan<char> characters = MemoryMarshal.Cast<byte, char>(payload);

#if NET
        return new string(characters);
#else
        return new string(characters.ToArray());
#endif
    }

    public static byte[] Encode(string value)
    {
        bool fitsLatin1 = true;

        foreach (char character in value)
        {
            if (character > 0xFF)
            {
                fitsLatin1 = false;

                break;
            }
        }

        if (fitsLatin1)
        {
            return [Latin1Prefix, .. EncodingCompat.Latin1.GetBytes(value)];
        }

        // Raw UTF-16 code-unit copy rather than Encoding.Unicode.GetBytes: see Decode for why.
        byte[] result = new byte[1 + (value.Length * 2)];
        result[0] = Utf16Prefix;
        MemoryMarshal.AsBytes(value.AsSpan()).CopyTo(result.AsSpan(1));

        return result;
    }
}
