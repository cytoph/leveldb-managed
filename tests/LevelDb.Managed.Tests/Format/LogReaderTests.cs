using System.Buffers.Binary;
using AwesomeAssertions;
using LevelDbManaged.Format;
using LevelDbManaged.Tests.Helpers;

namespace LevelDbManaged.Tests.Format;

public class LogReaderTests : TempDirFixture
{
    private IReadOnlyList<LogRecord> Act(byte[] fileContents)
    {
        string path = Path.Combine(TempDir, "000003.log");
        File.WriteAllBytes(path, fileContents);

        return [.. LogReader.ReadRecords(path)];
    }

    [Fact]
    public void ReadRecords_YieldsPayload_WhenRecordIsSingleFullFragment()
    {
        // Arrange
        byte[] payload = [0x01, 0x02, 0x03];
        byte[] file = Fragment(payload, type: 1);

        // Act
        IReadOnlyList<LogRecord> records = Act(file);

        // Assert
        records.Should().HaveCount(1);
        records[0].Offset.Should().Be(0);
        records[0].Payload.Should().Equal(payload);
    }

    [Fact]
    public void ReadRecords_ReassemblesPayload_WhenRecordSpansFirstMiddleLast()
    {
        // Arrange
        byte[] partOne = [0x01];
        byte[] partTwo = [0x02];
        byte[] partThree = [0x03];
        byte[] file = [.. Fragment(partOne, type: 2), .. Fragment(partTwo, type: 3), .. Fragment(partThree, type: 4)];

        // Act
        IReadOnlyList<LogRecord> records = Act(file);

        // Assert
        records.Should().HaveCount(1);
        records[0].Payload.Should().Equal(0x01, 0x02, 0x03);
    }

    [Fact]
    public void ReadRecords_SkipsPadding_WhenBlockRemainderIsShorterThanHeader()
    {
        // Arrange - fill block 0 so exactly 5 bytes remain (< HeaderSize=7), which are skipped when moving to next block
        byte[] bigPayload = new byte[LogReader.BlockSize - 7 - 5 - 7 - 1];
        byte[] smallPayload = [0xFF];
        byte[] file = [.. Fragment(bigPayload, type: 1), .. Fragment(smallPayload, type: 1), 0x00, 0x00, 0x00, 0x00, 0x00, .. Fragment([0xAB], type: 1)];

        // Act
        IReadOnlyList<LogRecord> records = Act(file);

        // Assert
        records.Should().HaveCount(3);
        records[2].Offset.Should().Be(LogReader.BlockSize);
        records[2].Payload.Should().Equal(0xAB);
    }

    [Fact]
    public void ReadRecords_Throws_WhenCrcDoesNotMatch()
    {
        // Arrange
        byte[] file = Fragment([0x01, 0x02], type: 1);
        file[0] ^= 0xFF;

        // Act
        Action act = () => Act(file);

        // Assert
        act.Should().Throw<LevelDbCorruptionException>().Which.Offset.Should().Be(0);
    }

    [Fact]
    public void ReadRecords_StopsSilently_WhenTrailingFragmentIsTruncated()
    {
        // Arrange
        byte[] complete = Fragment([0x01], type: 1);
        byte[] truncated = Fragment([0x02, 0x03], type: 1).AsSpan(0, 6).ToArray();
        byte[] file = [.. complete, .. truncated];

        // Act
        IReadOnlyList<LogRecord> records = Act(file);

        // Assert
        records.Should().HaveCount(1);
    }

    #region Helpers

    private static byte[] Fragment(byte[] payload, byte type)
    {
        byte[] typeAndPayload = [type, .. payload];
        uint maskedCrc = Crc32C.Mask(Crc32C.Compute(typeAndPayload));
        byte[] header = new byte[7];
        BinaryPrimitives.WriteUInt32LittleEndian(header, maskedCrc);
        BinaryPrimitives.WriteUInt16LittleEndian(header.AsSpan(4), (ushort)payload.Length);
        header[6] = type;

        return [.. header, .. payload];
    }

    #endregion // Helpers
}
