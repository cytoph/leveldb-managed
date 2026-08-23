namespace LevelDbManaged;

/// <summary>LevelDB's default key comparator: plain lexicographic (bytewise) ordering.</summary>
internal sealed class BytewiseComparer : IComparer<byte[]>
{
    public static BytewiseComparer Instance { get; } = new();

    private BytewiseComparer()
    {
    }

    public int Compare(byte[]? x, byte[]? y)
    {
        if (x is null) return y is null ? 0 : -1;

        if (y is null) return 1;

        return x.AsSpan().SequenceCompareTo(y);
    }
}
