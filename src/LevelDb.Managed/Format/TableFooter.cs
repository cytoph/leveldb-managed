using System.Buffers.Binary;

namespace LevelDbManaged.Format;

internal static class TableFooter
{
    public const int Length = 48;

    private const ulong Magic = 0xDB4775248B80FB57;

    public static (BlockHandle MetaindexHandle, BlockHandle IndexHandle) Parse(ReadOnlySpan<byte> footer)
    {
        if (footer.Length != Length) throw new InvalidDataException($"Table footer must be {Length} bytes, got {footer.Length}.");

        ulong magic = BinaryPrimitives.ReadUInt64LittleEndian(footer[40..]);
        if (magic != Magic) throw new InvalidDataException("Table footer magic number mismatch - not an sstable.");

        int offset = 0;
        BlockHandle metaindexHandle = BlockHandle.Parse(footer, ref offset);
        BlockHandle indexHandle = BlockHandle.Parse(footer, ref offset);

        return (metaindexHandle, indexHandle);
    }
}
