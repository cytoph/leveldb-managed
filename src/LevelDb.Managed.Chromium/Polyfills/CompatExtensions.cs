#if !NET

using System.Text;

namespace LevelDbManaged.Chromium;

/// <summary>Span-accepting overloads and helpers that the BCL only gained in .NET Core - keeps call sites identical across all target frameworks.</summary>
internal static class CompatExtensions
{
    public static string GetString(this Encoding encoding, ReadOnlySpan<byte> bytes) => encoding.GetString(bytes.ToArray());

    public static void Deconstruct<TKey, TValue>(this KeyValuePair<TKey, TValue> pair, out TKey key, out TValue value)
    {
        key = pair.Key;
        value = pair.Value;
    }
}

#endif
