using AwesomeAssertions;
using LevelDbManaged.Format;

namespace LevelDbManaged.Tests.Format;

public class BlockHandleTests
{
    private static BlockHandle Act(byte[] data, ref int offset) => BlockHandle.Parse(data, ref offset);

    [Fact]
    public void Parse_ReadsOffsetAndSize_WhenBothAreMultiByteVarints()
    {
        // Arrange - offset 300 (0xAC 0x02), size 128 (0x80 0x01)
        byte[] data = [0xAC, 0x02, 0x80, 0x01];
        int offset = 0;

        // Act
        BlockHandle result = Act(data, ref offset);

        // Assert
        result.Offset.Should().Be(300);
        result.Size.Should().Be(128);
        offset.Should().Be(4);
    }

    [Fact]
    public void Parse_Throws_WhenDataIsTruncated()
    {
        // Arrange
        byte[] data = [0xAC];

        // Act
        Action act = () => { int offset = 0; BlockHandle.Parse(data, ref offset); };

        // Assert
        act.Should().Throw<InvalidDataException>();
    }
}
