using System.Buffers.Binary;
using Snappier;

namespace LevelDbManaged.Format;

internal static class SstableReader
{
    private const int BlockTrailerLength = 5;

    public static IEnumerable<(byte[] InternalKey, byte[] Value)> ReadRecords(string path)
    {
        byte[] data = File.ReadAllBytes(path);
        if (data.Length < TableFooter.Length) throw new LevelDbCorruptionException("File is shorter than an sstable footer.", path, 0);

        BlockHandle indexHandle;

        try
        {
            (_, indexHandle) = TableFooter.Parse(data.AsSpan(data.Length - TableFooter.Length));
        }
        catch (InvalidDataException exception)
        {
            throw new LevelDbCorruptionException("Invalid sstable footer.", path, data.Length - TableFooter.Length, exception);
        }

        byte[] indexBlock = ReadBlock(data, indexHandle, path);
        List<BlockHandle> dataHandles = [];

        foreach ((byte[] _, byte[] handleBytes) in ReadBlockEntries(indexBlock, path, (long)indexHandle.Offset))
        {
            int handleOffset = 0;

            try
            {
                dataHandles.Add(BlockHandle.Parse(handleBytes, ref handleOffset));
            }
            catch (InvalidDataException exception)
            {
                throw new LevelDbCorruptionException("Invalid block handle in sstable index.", path, (long)indexHandle.Offset, exception);
            }
        }

        foreach (BlockHandle dataHandle in dataHandles)
        {
            byte[] dataBlock = ReadBlock(data, dataHandle, path);

            foreach ((byte[] Key, byte[] Value) entry in ReadBlockEntries(dataBlock, path, (long)dataHandle.Offset))
            {
                yield return entry;
            }
        }
    }

    private static IEnumerable<(byte[] Key, byte[] Value)> ReadBlockEntries(byte[] blockContents, string path, long blockOffset)
    {
        using IEnumerator<(byte[] Key, byte[] Value)> enumerator = BlockReader.ReadEntries(blockContents).GetEnumerator();

        while (true)
        {
            try
            {
                if (!enumerator.MoveNext())
                {
                    yield break;
                }
            }
            catch (InvalidDataException exception)
            {
                throw new LevelDbCorruptionException("Invalid block entry structure.", path, blockOffset, exception);
            }

            yield return enumerator.Current;
        }
    }

    private static byte[] ReadBlock(byte[] data, BlockHandle handle, string path)
    {
        long end = (long)handle.Offset + (long)handle.Size + BlockTrailerLength;
        if (end > data.Length) throw new LevelDbCorruptionException("Block extends past the end of the file.", path, (long)handle.Offset);

        ReadOnlySpan<byte> stored = data.AsSpan((int)handle.Offset, (int)handle.Size);
        byte compressionType = data[(int)handle.Offset + (int)handle.Size];
        uint storedCrc = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan((int)handle.Offset + (int)handle.Size + 1));

        ReadOnlySpan<byte> storedWithType = data.AsSpan((int)handle.Offset, (int)handle.Size + 1);
        uint expectedCrc = Crc32C.Mask(Crc32C.Compute(storedWithType));
        if (storedCrc != expectedCrc) throw new LevelDbCorruptionException("Block checksum mismatch.", path, (long)handle.Offset);

        return compressionType switch
        {
            0 => stored.ToArray(),
            1 => Snappy.DecompressToArray(stored),
            _ => throw new LevelDbCorruptionException($"Unsupported block compression type {compressionType}.", path, (long)handle.Offset),
        };
    }
}
