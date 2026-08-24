using System.Buffers.Binary;
using AwesomeAssertions;
using LevelDbManaged.Format;
using LevelDbManaged.Tests.Helpers;

namespace LevelDbManaged.Tests.Format;

public class LogWriterTests : TempDirFixture
{
    private static readonly Random s_random = new();

    private static byte[] Act(byte[] record, long existingLogLength) => LogWriter.Frame(record, existingLogLength);

    [Fact]
    public void Frame_ProducesSingleFullFragment_WhenRecordFitsCurrentBlock()
    {
        // Arrange
        byte[] record = [0x01, 0x02, 0x03];

        // Act
        byte[] result = Act(record, existingLogLength: 0);

        // Assert
        result.Should().HaveCount(10);
        BinaryPrimitives.ReadUInt16LittleEndian(result.AsSpan(4)).Should().Be(3);
        result[6].Should().Be(1);
        result.AsSpan(7).ToArray().Should().Equal(record);
    }

    [Fact]
    public void Frame_PadsBlockRemainder_WhenFewerThanSevenBytesRemain()
    {
        // Arrange - 32763 bytes into a block leaves 5 bytes: must be zero-padded before the fragment
        byte[] record = [0xAB];

        // Act
        byte[] result = Act(record, existingLogLength: LogReader.BlockSize - 5);

        // Assert
        result.AsSpan(0, 5).ToArray().Should().Equal(0x00, 0x00, 0x00, 0x00, 0x00);
        result[11].Should().Be(1);
        result.Should().HaveCount(5 + 7 + 1);
    }

    [Fact]
    public void Frame_SplitsIntoFirstAndLast_WhenRecordCrossesBlockBoundary()
    {
        // Arrange - 20 bytes of block space left (13 payload bytes fit), record needs 20 payload bytes
        byte[] record = new byte[20];
        s_random.NextBytes(record);

        // Act
        byte[] result = Act(record, existingLogLength: LogReader.BlockSize - 20);

        // Assert
        result[6].Should().Be(2);
        BinaryPrimitives.ReadUInt16LittleEndian(result.AsSpan(4)).Should().Be(13);
        result[20 + 6].Should().Be(4);
        BinaryPrimitives.ReadUInt16LittleEndian(result.AsSpan(20 + 4)).Should().Be(7);
    }

    [Theory]
    [InlineData(0, 100)]
    [InlineData(0, 40000)]
    [InlineData(32760, 70000)]
    [InlineData(12345, 3)]
    public void Frame_RoundTripsThroughLogReader_WhenAppendedAtVariousPositions(int existingLogLength, int recordLength)
    {
        // Arrange - the existing log tail is a real framed filler record sized so the new record
        // starts exactly at existingLogLength; the reader must then parse both records
        byte[] filler = new byte[FillerPayloadLength(existingLogLength)];
        byte[] fillerFramed = existingLogLength > 0 ? LogWriter.Frame(filler, 0) : [];
        byte[] record = new byte[recordLength];
        s_random.NextBytes(record);

        // Act
        byte[] framed = Act(record, fillerFramed.Length);

        // Assert
        string path = Path.Combine(TempDir, "000001.log");
        File.WriteAllBytes(path, [.. fillerFramed, .. framed]);
        List<LogRecord> records = [.. LogReader.ReadRecords(path)];
        records[^1].Payload.Should().Equal(record);
    }

    #region Helpers

    private static int FillerPayloadLength(int targetLength)
    {
        if (targetLength == 0)
        {
            return 0;
        }

        // A record of n payload bytes starting at offset 0 frames to n + 7 bytes while it stays
        // within the first block; the tested offsets keep the filler in one fragment.
        return targetLength - 7;
    }

    #endregion // Helpers
}
