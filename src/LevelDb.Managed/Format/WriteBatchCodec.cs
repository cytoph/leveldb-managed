using System.Buffers.Binary;

namespace LevelDbManaged.Format;

internal static class WriteBatchCodec
{
    private const int HeaderLength = 12;

    public static byte[] Serialize(WriteBatch batch, ulong sequence)
    {
        List<byte> buffer = new(HeaderLength);
        Span<byte> header = stackalloc byte[HeaderLength];
        BinaryPrimitives.WriteUInt64LittleEndian(header, sequence);
        BinaryPrimitives.WriteUInt32LittleEndian(header[8..], (uint)batch.Count);
        buffer.AddRange(header);

        foreach (BatchRecord record in batch.Records)
        {
            buffer.Add((byte)record.Operation);
            Varint.WriteUInt32(buffer, (uint)record.Key.Length);
            buffer.AddRange(record.Key);

            if (record.Operation == LevelDbOperation.Put)
            {
                Varint.WriteUInt32(buffer, (uint)record.Value!.Length);
                buffer.AddRange(record.Value);
            }
        }

        return [.. buffer];
    }

    public static (ulong Sequence, IReadOnlyList<BatchRecord> Records) Parse(ReadOnlySpan<byte> payload)
    {
        if (payload.Length < HeaderLength) throw new InvalidDataException("Write batch payload is shorter than its 12-byte header.");

        ulong sequence = BinaryPrimitives.ReadUInt64LittleEndian(payload);
        uint count = BinaryPrimitives.ReadUInt32LittleEndian(payload[8..]);
        int offset = HeaderLength;
        List<BatchRecord> records = [];

        for (uint index = 0; index < count; index++)
        {
            if (offset >= payload.Length) throw new InvalidDataException("Write batch payload ends before all records were read.");

            byte operationByte = payload[offset];
            offset++;

            if (operationByte is not (0 or 1)) throw new InvalidDataException($"Unknown write batch operation type {operationByte}.");

            LevelDbOperation operation = (LevelDbOperation)operationByte;
            byte[] key = ReadLengthPrefixed(payload, ref offset);
            byte[]? value = operation == LevelDbOperation.Put ? ReadLengthPrefixed(payload, ref offset) : null;

            records.Add(new BatchRecord(operation, key, value));
        }

        return (sequence, records);
    }

    private static byte[] ReadLengthPrefixed(ReadOnlySpan<byte> payload, ref int offset)
    {
        uint length = Varint.ReadUInt32(payload, ref offset);
        if (offset + length > payload.Length) throw new InvalidDataException("Length-prefixed field extends past the end of the payload.");

        byte[] result = payload.Slice(offset, (int)length).ToArray();
        offset += (int)length;

        return result;
    }
}
