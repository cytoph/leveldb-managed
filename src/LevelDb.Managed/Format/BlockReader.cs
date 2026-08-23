using System.Buffers.Binary;

namespace LevelDbManaged.Format;

internal static class BlockReader
{
    public static IEnumerable<(byte[] Key, byte[] Value)> ReadEntries(byte[] blockContents)
    {
        if (blockContents.Length < 4) throw new InvalidDataException("Block is too short to hold a restart count.");

        uint numRestarts = BinaryPrimitives.ReadUInt32LittleEndian(blockContents.AsSpan(blockContents.Length - 4));
        long restartsStart = blockContents.Length - 4 - (long)numRestarts * 4;
        if (restartsStart < 0) throw new InvalidDataException("Block restart array extends past the start of the block.");

        int entriesEnd = (int)restartsStart;
        int offset = 0;
        byte[] previousKey = [];

        while (offset < entriesEnd)
        {
            uint shared = Varint.ReadUInt32(blockContents, ref offset);
            uint nonShared = Varint.ReadUInt32(blockContents, ref offset);
            uint valueLength = Varint.ReadUInt32(blockContents, ref offset);

            if (shared > previousKey.Length) throw new InvalidDataException("Block entry shares more bytes than the previous key has.");
            if (offset + nonShared + valueLength > entriesEnd) throw new InvalidDataException("Block entry extends into the restart array.");

            byte[] key = [.. previousKey.AsSpan(0, (int)shared), .. blockContents.AsSpan(offset, (int)nonShared)];
            offset += (int)nonShared;
            byte[] value = blockContents.AsSpan(offset, (int)valueLength).ToArray();
            offset += (int)valueLength;
            previousKey = key;

            yield return (key, value);
        }
    }
}
