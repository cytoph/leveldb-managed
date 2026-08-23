using AwesomeAssertions;
using LevelDbManaged.Format;
using LevelDbManaged.Tests.Helpers;

namespace LevelDbManaged.Tests.Format;

public class InternalKeyTests
{
    private static (byte[] UserKey, ulong Sequence, LevelDbOperation Operation) Act(byte[] internalKey) => InternalKey.Parse(internalKey);

    [Fact]
    public void Parse_ExtractsUserKeySequenceAndOperation_WhenKeyIsValid()
    {
        // Arrange
        byte[] internalKey = SstableBuilder.EncodeInternalKey([0x6B, 0x65, 0x79], sequence: 12345, LevelDbOperation.Put);

        // Act
        (byte[] userKey, ulong sequence, LevelDbOperation operation) = Act(internalKey);

        // Assert
        userKey.Should().Equal(0x6B, 0x65, 0x79);
        sequence.Should().Be(12345);
        operation.Should().Be(LevelDbOperation.Put);
    }

    [Fact]
    public void Parse_ExtractsDeleteOperation_WhenKeyIsTombstone()
    {
        // Arrange
        byte[] internalKey = SstableBuilder.EncodeInternalKey([0x6B], sequence: 1, LevelDbOperation.Delete);

        // Act
        (byte[] userKey, ulong sequence, LevelDbOperation operation) = Act(internalKey);

        // Assert
        operation.Should().Be(LevelDbOperation.Delete);
    }

    [Fact]
    public void Parse_Throws_WhenKeyIsShorterThanTrailer()
    {
        // Arrange
        byte[] internalKey = [0x01, 0x02];

        // Act
        Action act = () => Act(internalKey);

        // Assert
        act.Should().Throw<InvalidDataException>();
    }

    [Fact]
    public void Parse_Throws_WhenOperationByteIsUnknown()
    {
        // Arrange
        byte[] internalKey = [0x6B, 0x07, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00];

        // Act
        Action act = () => Act(internalKey);

        // Assert
        act.Should().Throw<InvalidDataException>();
    }
}
