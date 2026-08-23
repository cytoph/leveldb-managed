namespace LevelDbManaged.Format;

internal readonly record struct BlockHandle(ulong Offset, ulong Size)
{
    public static BlockHandle Parse(ReadOnlySpan<byte> data, ref int offset)
    {
        ulong blockOffset = Varint.ReadUInt64(data, ref offset);
        ulong blockSize = Varint.ReadUInt64(data, ref offset);

        return new BlockHandle(blockOffset, blockSize);
    }
}
