using System.Buffers.Binary;

namespace LevelDbManaged.Format;

internal readonly record struct LogRecord(long Offset, byte[] Payload);

internal static class LogReader
{
    public const int BlockSize = 32768;

    private const int HeaderSize = 7;
    private const byte FullType = 1;
    private const byte FirstType = 2;
    private const byte MiddleType = 3;
    private const byte LastType = 4;

    public static IEnumerable<LogRecord> ReadRecords(string path)
    {
        byte[] data = File.ReadAllBytes(path);
        int offset = 0;
        long recordStart = -1;
        List<byte> pending = [];

        while (offset < data.Length)
        {
            int blockRemaining = BlockSize - (offset % BlockSize);

            if (blockRemaining < HeaderSize)
            {
                offset += blockRemaining;

                continue;
            }

            if (offset + HeaderSize > data.Length)
            {
                yield break;
            }

            uint storedCrc = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(offset));
            ushort length = BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(offset + 4));
            byte type = data[offset + 6];

            if (type == 0 && length == 0 && storedCrc == 0)
            {
                offset += blockRemaining;

                continue;
            }

            if (offset + HeaderSize + length > data.Length)
            {
                yield break;
            }

            ReadOnlySpan<byte> typeAndPayload = data.AsSpan(offset + 6, 1 + length);
            uint expectedCrc = Crc32C.Mask(Crc32C.Compute(typeAndPayload));
            if (storedCrc != expectedCrc) throw new LevelDbCorruptionException("Log fragment checksum mismatch.", path, offset);

            byte[] payload = data.AsSpan(offset + HeaderSize, length).ToArray();

            switch (type)
            {
                case FullType when pending.Count == 0:
                    yield return new LogRecord(offset, payload);

                    break;

                case FirstType when pending.Count == 0:
                    recordStart = offset;
                    pending.AddRange(payload);

                    break;

                case MiddleType when pending.Count > 0:
                    pending.AddRange(payload);

                    break;

                case LastType when pending.Count > 0:
                    pending.AddRange(payload);

                    yield return new LogRecord(recordStart, [.. pending]);

                    pending.Clear();
                    recordStart = -1;

                    break;

                default:
                    throw new LevelDbCorruptionException($"Unexpected log fragment type {type} at this position.", path, offset);
            }

            offset += HeaderSize + length;
        }
    }
}
