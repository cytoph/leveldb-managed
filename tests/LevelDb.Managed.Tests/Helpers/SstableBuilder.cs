using System.Buffers.Binary;
using LevelDbManaged.Format;
using Snappier;

namespace LevelDbManaged.Tests.Helpers;

internal static class SstableBuilder
{
    public static byte[] EncodeInternalKey(byte[] userKey, ulong sequence, LevelDbOperation operation)
    {
        byte[] trailer = new byte[8];
        BinaryPrimitives.WriteUInt64LittleEndian(trailer, (sequence << 8) | (byte)operation);

        return [.. userKey, .. trailer];
    }

    public static byte[] Build(IReadOnlyList<(byte[] InternalKey, byte[] Value)> records, bool compress)
    {
        byte[] dataBlock = BuildBlockContents(records);
        List<byte> file = [];
        BlockHandle dataHandle = AppendBlock(file, dataBlock, compress);

        // The index block maps a separator key (>= last data block key; the last key itself is valid) to the data block's handle.
        List<byte> handleValue = [];
        Varint.WriteUInt64(handleValue, dataHandle.Offset);
        Varint.WriteUInt64(handleValue, dataHandle.Size);
        byte[] indexBlock = BuildBlockContents([(records[^1].InternalKey, [.. handleValue])]);
        BlockHandle indexHandle = AppendBlock(file, indexBlock, compress: false);

        byte[] metaindexBlock = BuildBlockContents([]);
        BlockHandle metaindexHandle = AppendBlock(file, metaindexBlock, compress: false);

        List<byte> footer = [];
        Varint.WriteUInt64(footer, metaindexHandle.Offset);
        Varint.WriteUInt64(footer, metaindexHandle.Size);
        Varint.WriteUInt64(footer, indexHandle.Offset);
        Varint.WriteUInt64(footer, indexHandle.Size);

        while (footer.Count < 40)
        {
            footer.Add(0x00);
        }

        Span<byte> magic = stackalloc byte[8];
        BinaryPrimitives.WriteUInt64LittleEndian(magic, 0xDB4775248B80FB57);
        footer.AddRange(magic);
        file.AddRange(footer);

        return [.. file];
    }

    private static byte[] BuildBlockContents(IReadOnlyList<(byte[] Key, byte[] Value)> entries)
    {
        List<byte> block = [];

        foreach ((byte[] key, byte[] value) in entries)
        {
            Varint.WriteUInt32(block, 0);
            Varint.WriteUInt32(block, (uint)key.Length);
            Varint.WriteUInt32(block, (uint)value.Length);
            block.AddRange(key);
            block.AddRange(value);
        }

        Span<byte> scratch = stackalloc byte[4];
        BinaryPrimitives.WriteUInt32LittleEndian(scratch, 0);
        block.AddRange(scratch);
        BinaryPrimitives.WriteUInt32LittleEndian(scratch, 1);
        block.AddRange(scratch);

        return [.. block];
    }

    private static BlockHandle AppendBlock(List<byte> file, byte[] blockContents, bool compress)
    {
        byte[] stored = compress ? Snappy.CompressToArray(blockContents) : blockContents;
        byte compressionByte = compress ? (byte)1 : (byte)0;
        ulong offset = (ulong)file.Count;
        file.AddRange(stored);
        file.Add(compressionByte);

        byte[] storedWithType = [.. stored, compressionByte];
        uint maskedCrc = Crc32C.Mask(Crc32C.Compute(storedWithType));
        Span<byte> crcBytes = stackalloc byte[4];
        BinaryPrimitives.WriteUInt32LittleEndian(crcBytes, maskedCrc);
        file.AddRange(crcBytes);

        return new BlockHandle(offset, (ulong)stored.Length);
    }
}
