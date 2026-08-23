using System.Buffers.Binary;

namespace LevelDbManaged.Format;

internal static class LogWriter
{
    private const int HeaderSize = 7;
    private const byte FullType = 1;
    private const byte FirstType = 2;
    private const byte MiddleType = 3;
    private const byte LastType = 4;

    public static byte[] Frame(ReadOnlySpan<byte> record, long existingLogLength)
    {
        List<byte> output = [];
        int blockOffset = (int)(existingLogLength % LogReader.BlockSize);
        int recordOffset = 0;
        bool isFirstFragment = true;
        Span<byte> header = stackalloc byte[HeaderSize];

        while (isFirstFragment || recordOffset < record.Length)
        {
            int blockRemaining = LogReader.BlockSize - blockOffset;

            if (blockRemaining < HeaderSize)
            {
                for (int padIndex = 0; padIndex < blockRemaining; padIndex++)
                {
                    output.Add(0x00);
                }

                blockOffset = 0;
                blockRemaining = LogReader.BlockSize;
            }

            int fragmentLength = Math.Min(record.Length - recordOffset, blockRemaining - HeaderSize);
            bool isLastFragment = recordOffset + fragmentLength == record.Length;
            byte type = (isFirstFragment, isLastFragment) switch
            {
                (true, true) => FullType,
                (true, false) => FirstType,
                (false, false) => MiddleType,
                (false, true) => LastType,
            };

            ReadOnlySpan<byte> fragment = record.Slice(recordOffset, fragmentLength);
            byte[] typeAndPayload = [type, .. fragment];
            uint maskedCrc = Crc32C.Mask(Crc32C.Compute(typeAndPayload));
            BinaryPrimitives.WriteUInt32LittleEndian(header, maskedCrc);
            BinaryPrimitives.WriteUInt16LittleEndian(header[4..], (ushort)fragmentLength);
            header[6] = type;
            output.AddRange(header);
            output.AddRange(fragment);

            recordOffset += fragmentLength;
            blockOffset += HeaderSize + fragmentLength;
            isFirstFragment = false;
        }

        return [.. output];
    }
}
