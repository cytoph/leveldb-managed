using System.Buffers.Binary;
using AwesomeAssertions;
using LevelDbManaged.Format;

namespace LevelDbManaged.Tests.Format;

public class TableFooterTests
{
    private static (BlockHandle MetaindexHandle, BlockHandle IndexHandle) Act(byte[] footer) => TableFooter.Parse(footer);

    [Fact]
    public void Parse_ReturnsBothHandles_WhenFooterIsValid()
    {
        // Arrange - metaindex at (100, 20), index at (300, 128)
        byte[] footer = BuildFooter([0x64, 0x14, 0xAC, 0x02, 0x80, 0x01]);

        // Act
        (BlockHandle metaindexHandle, BlockHandle indexHandle) = Act(footer);

        // Assert
        metaindexHandle.Should().Be(new BlockHandle(100, 20));
        indexHandle.Should().Be(new BlockHandle(300, 128));
    }

    [Fact]
    public void Parse_Throws_WhenMagicIsWrong()
    {
        // Arrange
        byte[] footer = BuildFooter([0x64, 0x14, 0xAC, 0x02, 0x80, 0x01]);
        footer[47] ^= 0xFF;

        // Act
        Action act = () => Act(footer);

        // Assert
        act.Should().Throw<InvalidDataException>();
    }

    [Fact]
    public void Parse_Throws_WhenFooterHasWrongLength()
    {
        // Arrange
        byte[] footer = new byte[47];

        // Act
        Action act = () => Act(footer);

        // Assert
        act.Should().Throw<InvalidDataException>();
    }

    #region Helpers

    private static byte[] BuildFooter(byte[] handleBytes)
    {
        byte[] footer = new byte[48];
        handleBytes.CopyTo(footer, 0);
        BinaryPrimitives.WriteUInt64LittleEndian(footer.AsSpan(40), 0xDB4775248B80FB57);

        return footer;
    }

    #endregion // Helpers
}
