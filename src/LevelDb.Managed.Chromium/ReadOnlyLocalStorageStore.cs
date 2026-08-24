using System.Text;

namespace LevelDbManaged.Chromium;

/// <summary>A read-only view of a Chromium Local Storage LevelDB.</summary>
/// <remarks>Instances are not thread-safe and are intended for single-threaded use.</remarks>
public class ReadOnlyLocalStorageStore : IDisposable
{
    private protected static readonly byte[] s_metaPrefix = "META:"u8.ToArray();

    private protected readonly ReadOnlyLevelDb _db;

    internal ReadOnlyLocalStorageStore(ReadOnlyLevelDb db)
    {
        _db = db;
    }

    /// <summary>Enumerates the storage keys (origins) present in the store.</summary>
    /// <exception cref="LevelDbCorruptionException">The store is corrupt or malformed.</exception>
    /// <exception cref="IOException">The store could not be read.</exception>
    public IEnumerable<string> EnumerateStorageKeys()
    {
        foreach (KeyValuePair<byte[], byte[]> entry in _db.Enumerate())
        {
            if (entry.Key.Length > s_metaPrefix.Length && entry.Key.AsSpan(0, s_metaPrefix.Length).SequenceEqual(s_metaPrefix))
            {
                yield return EncodingCompat.Latin1.GetString(entry.Key.AsSpan(s_metaPrefix.Length));
            }
        }
    }

    /// <summary>Returns all live items for the storage key, script keys and values decoded.</summary>
    /// <exception cref="LevelDbCorruptionException">The store is corrupt or malformed, including malformed Chromium string values.</exception>
    /// <exception cref="IOException">The store could not be read.</exception>
    public IReadOnlyDictionary<string, string> GetItems(string storageKey)
    {
        byte[] recordPrefix = BuildRecordPrefix(storageKey);
        Dictionary<string, string> items = new();

        foreach (KeyValuePair<byte[], byte[]> entry in _db.Enumerate())
        {
            if (entry.Key.Length <= recordPrefix.Length || !entry.Key.AsSpan(0, recordPrefix.Length).SequenceEqual(recordPrefix)) continue;

            try
            {
                string scriptKey = ChromiumString.Decode(entry.Key.AsSpan(recordPrefix.Length));

                items[scriptKey] = ChromiumString.Decode(entry.Value);
            }
            catch (InvalidDataException exception)
            {
                throw new LevelDbCorruptionException("Invalid Chromium string in local storage record.", exception);
            }
        }

        return items;
    }

    /// <summary>Releases resources held by this instance.</summary>
    public void Dispose()
    {
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }

    /// <summary>Releases resources held by this instance. Overridden by derived types that hold disposable state.</summary>
    /// <param name="disposing">True when called from <see cref="Dispose()"/>; false when called from a finalizer.</param>
    protected virtual void Dispose(bool disposing)
    {
        if (disposing)
        {
            _db.Dispose();
        }
    }

    private protected static byte[] BuildRecordPrefix(string storageKey) => [0x5F, .. EncodingCompat.Latin1.GetBytes(storageKey), 0x00];
}
