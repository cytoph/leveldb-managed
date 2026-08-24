#if !NET

namespace LevelDbManaged;

/// <summary>Span-accepting overloads that the BCL only gained in .NET Core - keeps call sites identical across all target frameworks.</summary>
internal static class CompatExtensions
{
    public static void AddRange(this List<byte> list, ReadOnlySpan<byte> span)
    {
        foreach (byte value in span)
        {
            list.Add(value);
        }
    }

    public static void Write(this Stream stream, ReadOnlySpan<byte> buffer)
    {
        byte[] array = buffer.ToArray();

        stream.Write(array, 0, array.Length);
    }
}

#endif
