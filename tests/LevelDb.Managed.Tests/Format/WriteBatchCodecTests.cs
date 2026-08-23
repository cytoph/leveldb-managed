using AwesomeAssertions;
using LevelDbManaged.Format;

namespace LevelDbManaged.Tests.Format;

public class WriteBatchCodecTests
{
    #region Serialize

    [Fact]
    public void Serialize_ProducesLevelDbLayout_WhenBatchHasPutAndDelete()
    {
        // Arrange
        WriteBatch batch = new();
        batch.Put([0x6B], [0x76, 0x76]);
        batch.Delete([0x64]);

        // Act
        byte[] result = WriteBatchCodec.Serialize(batch, 7);

        // Assert
        byte[] expected =
        [
            0x07, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, // sequence 7, u64 LE
            0x02, 0x00, 0x00, 0x00,                         // count 2, u32 LE
            0x01, 0x01, 0x6B, 0x02, 0x76, 0x76,             // put, key "k", value "vv"
            0x00, 0x01, 0x64,                               // delete, key "d"
        ];
        result.Should().Equal(expected);
    }

    #endregion // Serialize

    #region Parse

    [Fact]
    public void Parse_RoundTripsSerializedBatch_WhenBatchHasPutAndDelete()
    {
        // Arrange
        WriteBatch batch = new();
        batch.Put([0x01, 0x02], [0x03]);
        batch.Delete([0x04]);
        byte[] payload = WriteBatchCodec.Serialize(batch, 42);

        // Act
        (ulong sequence, IReadOnlyList<BatchRecord> records) = WriteBatchCodec.Parse(payload);

        // Assert
        sequence.Should().Be(42);
        records.Should().HaveCount(2);
        records[0].Operation.Should().Be(LevelDbOperation.Put);
        records[0].Key.Should().Equal(0x01, 0x02);
        records[0].Value.Should().Equal(0x03);
        records[1].Operation.Should().Be(LevelDbOperation.Delete);
        records[1].Key.Should().Equal(0x04);
        records[1].Value.Should().BeNull();
    }

    [Fact]
    public void Parse_Throws_WhenOperationByteIsUnknown()
    {
        // Arrange
        byte[] payload =
        [
            0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
            0x01, 0x00, 0x00, 0x00,
            0x05, 0x01, 0x6B,
        ];

        // Act
        Action act = () => WriteBatchCodec.Parse(payload);

        // Assert
        act.Should().Throw<InvalidDataException>();
    }

    [Fact]
    public void Parse_Throws_WhenPayloadIsShorterThanHeader()
    {
        // Arrange
        byte[] payload = [0x01, 0x02, 0x03];

        // Act
        Action act = () => WriteBatchCodec.Parse(payload);

        // Assert
        act.Should().Throw<InvalidDataException>();
    }

    #endregion // Parse
}
