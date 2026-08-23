namespace LevelDbManaged;

/// <summary>A single raw record from a LevelDB data file - live, superseded, or deleted.</summary>
/// <param name="Key">The user key.</param>
/// <param name="Value">The value, or null for a deletion tombstone.</param>
/// <param name="SequenceNumber">The database-wide sequence number; higher wins.</param>
/// <param name="Operation">Whether the record is a put or a delete.</param>
/// <param name="SourceFile">The name of the data file the record came from.</param>
public sealed record LevelDbRecord(byte[] Key, byte[]? Value, ulong SequenceNumber, LevelDbOperation Operation, string SourceFile);
