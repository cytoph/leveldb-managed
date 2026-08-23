namespace LevelDbManaged;

/// <summary>An ordered set of put and delete operations applied atomically to a database.</summary>
public sealed class WriteBatch
{
    private readonly List<BatchRecord> _records = [];

    /// <summary>The number of operations in the batch.</summary>
    public int Count => _records.Count;

    internal IReadOnlyList<BatchRecord> Records => _records;

    /// <summary>Adds a key/value insertion or update to the batch.</summary>
    public void Put(ReadOnlySpan<byte> key, ReadOnlySpan<byte> value) => _records.Add(new BatchRecord(LevelDbOperation.Put, key.ToArray(), value.ToArray()));

    /// <summary>Adds a deletion to the batch.</summary>
    public void Delete(ReadOnlySpan<byte> key) => _records.Add(new BatchRecord(LevelDbOperation.Delete, key.ToArray(), null));
}

internal readonly record struct BatchRecord(LevelDbOperation Operation, byte[] Key, byte[]? Value);
