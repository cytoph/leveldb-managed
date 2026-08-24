using System.Text;
using LevelDbManaged.Format;

namespace LevelDbManaged.Chromium.Tests.Helpers;

internal static class LocalStorageDbBuilder
{
    public static void Build(string directory, ulong startSequence, IReadOnlyList<(byte[] Key, byte[]? Value)> records)
    {
        WriteBatch batch = new();

        foreach ((byte[] key, byte[]? value) in records)
        {
            if (value is null)
            {
                batch.Delete(key);
            }
            else
            {
                batch.Put(key, value);
            }
        }

        byte[] framed = LogWriter.Frame(WriteBatchCodec.Serialize(batch, startSequence), 0);
        File.WriteAllBytes(Path.Combine(directory, "000004.log"), framed);
    }

    public static byte[] RecordKey(string storageKey, string scriptKey) => [0x5F, .. EncodingCompat.Latin1.GetBytes(storageKey), 0x00, .. ChromiumString.Encode(scriptKey)];

    public static byte[] MetaKey(string storageKey) => [.. "META:"u8, .. EncodingCompat.Latin1.GetBytes(storageKey)];
}
