using LevelDbManaged.Format;

namespace LevelDbManaged;

/// <summary>A writable LevelDB database. Writing appends to the active log and requires the owning application to be closed.</summary>
/// <remarks>Instances are not thread-safe and are intended for single-threaded use.</remarks>
public sealed class LevelDb : ReadOnlyLevelDb
{
    private readonly string _activeLogPath;
    private ulong _lastSequence;

    private LevelDb(string directory, LevelDbOptions? options)
        : base(directory, options)
    {
        ManifestState state = Manifest.Read(directory);
        _activeLogPath = Path.Combine(directory, $"{state.LogNumber:D6}.log");
        _lastSequence = Math.Max(state.LastSequence, _maxSequence);
    }

    /// <summary>Atomically appends the batch to the database.</summary>
    /// <exception cref="IOException">The log file could not be written.</exception>
    public void Write(WriteBatch batch)
    {
        if (batch.Count == 0) return;

        ulong sequence = _lastSequence + 1;
        byte[] payload = WriteBatchCodec.Serialize(batch, sequence);
        long existingLength = File.Exists(_activeLogPath) ? new FileInfo(_activeLogPath).Length : 0;
        byte[] framed = LogWriter.Frame(payload, existingLength);

        using (FileStream stream = new(_activeLogPath, FileMode.Append, FileAccess.Write))
        {
            stream.Write(framed);
        }

        for (int index = 0; index < batch.Records.Count; index++)
        {
            BatchRecord batchRecord = batch.Records[index];

            Apply(new LevelDbRecord(batchRecord.Key, batchRecord.Value, sequence + (ulong)index, batchRecord.Operation, Path.GetFileName(_activeLogPath)));
        }

        _lastSequence = sequence + (ulong)batch.Count - 1;
    }

    /// <summary>Opens an existing database for reading and writing. The owning application must be closed.</summary>
    /// <exception cref="LevelDbCorruptionException">The database is corrupt or malformed.</exception>
    /// <exception cref="IOException">The database files could not be read.</exception>
    public static LevelDb Open(string directory, LevelDbOptions? options = null) => new(directory, options);

    /// <summary>Opens a database read-only, without taking the LevelDB lock - safe while the owning application is running.</summary>
    /// <exception cref="LevelDbCorruptionException">The database is corrupt or malformed.</exception>
    /// <exception cref="IOException">The database files could not be read.</exception>
    public static ReadOnlyLevelDb OpenReadOnly(string directory, LevelDbOptions? options = null) => new(directory, options);
}
