namespace LevelDbManaged;

/// <summary>A read-only view of a LevelDB database, materialized lock-free from the on-disk files.</summary>
/// <remarks>Instances are not thread-safe and are intended for single-threaded use.</remarks>
public class ReadOnlyLevelDb : IDisposable
{
    private protected readonly string _directory;
    private protected readonly SortedDictionary<byte[], byte[]> _map;
    private protected ulong _maxSequence;

    internal ReadOnlyLevelDb(string directory, LevelDbOptions? options)
    {
        _directory = directory;
        IComparer<byte[]> comparator = options?.Comparator ?? BytewiseComparer.Instance;
        _map = new SortedDictionary<byte[], byte[]>(comparator);

        LevelDbRecordReader reader = new(directory);
        List<LevelDbRecord> records = [.. reader.ReadRecords()];
        records.Sort((left, right) => left.SequenceNumber.CompareTo(right.SequenceNumber));

        foreach (LevelDbRecord record in records)
        {
            Apply(record);
        }
    }

    /// <summary>Returns the live value for the key, or null when the key is absent or deleted. The returned array must not be mutated.</summary>
    /// <remarks>Operates on state already materialized by <see cref="LevelDb.Open"/>/<see cref="LevelDb.OpenReadOnly"/>; it does not itself throw <see cref="LevelDbCorruptionException"/> or perform I/O.</remarks>
    public byte[]? Get(ReadOnlySpan<byte> key)
    {
        _map.TryGetValue(key.ToArray(), out byte[]? value);

        return value;
    }

    /// <summary>Enumerates all live key/value pairs in comparator order. The arrays must not be mutated.</summary>
    /// <remarks>Operates on state already materialized by <see cref="LevelDb.Open"/>/<see cref="LevelDb.OpenReadOnly"/>; it does not itself throw <see cref="LevelDbCorruptionException"/> or perform I/O.</remarks>
    public IEnumerable<KeyValuePair<byte[], byte[]>> Enumerate() => _map;

    /// <summary>Releases resources held by this instance. A no-op today; present for using-idiom symmetry.</summary>
    public void Dispose()
    {
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }

    private protected void Apply(LevelDbRecord record)
    {
        if (record.SequenceNumber > _maxSequence)
        {
            _maxSequence = record.SequenceNumber;
        }

        if (record.Operation == LevelDbOperation.Put)
        {
            _map[record.Key] = record.Value!;
        }
        else
        {
            _map.Remove(record.Key);
        }
    }

    /// <summary>Releases resources held by this instance. Overridden by derived types that hold disposable state.</summary>
    /// <param name="disposing">True when called from <see cref="Dispose()"/>; false when called from a finalizer.</param>
    protected virtual void Dispose(bool disposing)
    {
    }
}
