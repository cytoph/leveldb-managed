using LevelDbManaged;

namespace LevelDbManaged.Chromium;

/// <summary>A writable Chromium Local Storage store. Writing requires the owning application to be closed.</summary>
/// <remarks>Instances are not thread-safe and are intended for single-threaded use.</remarks>
public sealed class LocalStorageStore : ReadOnlyLocalStorageStore
{
    private readonly LevelDb _writableDb;

    private LocalStorageStore(LevelDb db)
        : base(db)
    {
        _writableDb = db;
    }

    /// <summary>Writes all items for the storage key as one atomic batch. No-op when <paramref name="items"/> is empty.</summary>
    /// <remarks>
    /// This version writes no <c>META:</c> bookkeeping record. Items written for a storage key with no existing
    /// <c>META:</c> record are not returned by <see cref="ReadOnlyLocalStorageStore.EnumerateStorageKeys"/> - Chromium's own bookkeeping is
    /// intentionally left untouched. Intended for updating storage keys that already exist in the store.
    /// </remarks>
    /// <exception cref="IOException">The batch could not be written.</exception>
    public void PutItems(string storageKey, IReadOnlyDictionary<string, string> items)
    {
        if (items.Count == 0) return;

        byte[] recordPrefix = BuildRecordPrefix(storageKey);
        WriteBatch batch = new();

        foreach ((string scriptKey, string value) in items)
        {
            byte[] key = [.. recordPrefix, .. ChromiumString.Encode(scriptKey)];

            batch.Put(key, ChromiumString.Encode(value));
        }

        _writableDb.Write(batch);
    }

    /// <summary>Opens an existing Local Storage store for reading and writing. The owning application must be closed.</summary>
    /// <exception cref="LevelDbCorruptionException">The store is corrupt or malformed.</exception>
    /// <exception cref="IOException">The store could not be read, for example because another process holds an incompatible lock.</exception>
    public static LocalStorageStore Open(string directory)
    {
        LevelDb db = LevelDb.Open(directory);

        return new LocalStorageStore(db);
    }

    /// <summary>Opens a Local Storage store read-only, safe while the owning application is running.</summary>
    /// <exception cref="LevelDbCorruptionException">The store is corrupt or malformed.</exception>
    /// <exception cref="IOException">The store could not be read.</exception>
    public static ReadOnlyLocalStorageStore OpenReadOnly(string directory)
    {
        ReadOnlyLevelDb db = LevelDb.OpenReadOnly(directory);

        return new ReadOnlyLocalStorageStore(db);
    }
}
