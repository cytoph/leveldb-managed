using System.Buffers.Binary;

namespace LevelDbManaged.Format;

internal static class InternalKey
{
    private const int TrailerLength = 8;

    public static (byte[] UserKey, ulong Sequence, LevelDbOperation Operation) Parse(byte[] internalKey)
    {
        if (internalKey.Length < TrailerLength) throw new InvalidDataException("Internal key is shorter than its 8-byte trailer.");

        ulong trailer = BinaryPrimitives.ReadUInt64LittleEndian(internalKey.AsSpan(internalKey.Length - TrailerLength));
        byte operationByte = (byte)trailer;
        if (operationByte is not (0 or 1)) throw new InvalidDataException($"Unknown internal key operation type {operationByte}.");

        byte[] userKey = internalKey.AsSpan(0, internalKey.Length - TrailerLength).ToArray();

        return (userKey, trailer >> 8, (LevelDbOperation)operationByte);
    }
}
