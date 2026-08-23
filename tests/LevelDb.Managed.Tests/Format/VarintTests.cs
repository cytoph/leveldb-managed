using AwesomeAssertions;
using LevelDbManaged.Format;

namespace LevelDbManaged.Tests.Format;

public class VarintTests
{
    #region ReadUInt32

    [Theory]
    [InlineData(new byte[] { 0x00 }, 0u, 1)]
    [InlineData(new byte[] { 0x7F }, 127u, 1)]
    [InlineData(new byte[] { 0x80, 0x01 }, 128u, 2)]
    [InlineData(new byte[] { 0xAC, 0x02 }, 300u, 2)]
    [InlineData(new byte[] { 0xFF, 0xFF, 0xFF, 0xFF, 0x0F }, uint.MaxValue, 5)]
    public void ReadUInt32_ReturnsValueAndAdvancesOffset_WhenEncodingIsValid(byte[] data, uint expected, int expectedOffset)
    {
        // Arrange
        int offset = 0;

        // Act
        uint result = Varint.ReadUInt32(data, ref offset);

        // Assert
        result.Should().Be(expected);
        offset.Should().Be(expectedOffset);
    }

    [Fact]
    public void ReadUInt32_Throws_WhenValueExceedsUInt32()
    {
        // Arrange
        byte[] data = [0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0x01];
        int offset = 0;

        // Act
        Action act = () => { int localOffset = offset; Varint.ReadUInt32(data, ref localOffset); };

        // Assert
        act.Should().Throw<InvalidDataException>();
    }

    #endregion // ReadUInt32

    #region ReadUInt64

    [Theory]
    [InlineData(new byte[] { 0x00 }, 0ul, 1)]
    [InlineData(new byte[] { 0x80, 0x80, 0x80, 0x80, 0x10 }, 4294967296ul, 5)]
    [InlineData(new byte[] { 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0x01 }, ulong.MaxValue, 10)]
    public void ReadUInt64_ReturnsValueAndAdvancesOffset_WhenEncodingIsValid(byte[] data, ulong expected, int expectedOffset)
    {
        // Arrange
        int offset = 0;

        // Act
        ulong result = Varint.ReadUInt64(data, ref offset);

        // Assert
        result.Should().Be(expected);
        offset.Should().Be(expectedOffset);
    }

    [Fact]
    public void ReadUInt64_Throws_WhenDataIsTruncated()
    {
        // Arrange
        byte[] data = [0x80, 0x80];
        int offset = 0;

        // Act
        Action act = () => { int localOffset = offset; Varint.ReadUInt64(data, ref localOffset); };

        // Assert
        act.Should().Throw<InvalidDataException>();
    }

    [Fact]
    public void ReadUInt64_Throws_WhenVarintExceedsTenBytes()
    {
        // Arrange
        byte[] data = [0x80, 0x80, 0x80, 0x80, 0x80, 0x80, 0x80, 0x80, 0x80, 0x80, 0x01];
        int offset = 0;

        // Act
        Action act = () => { int localOffset = offset; Varint.ReadUInt64(data, ref localOffset); };

        // Assert
        act.Should().Throw<InvalidDataException>();
    }

    [Fact]
    public void ReadUInt64_ReadsConsecutiveValues_WhenOffsetIsReused()
    {
        // Arrange
        byte[] data = [0x2A, 0xAC, 0x02];
        int offset = 0;

        // Act
        ulong first = Varint.ReadUInt64(data, ref offset);
        ulong second = Varint.ReadUInt64(data, ref offset);

        // Assert
        first.Should().Be(42);
        second.Should().Be(300);
        offset.Should().Be(3);
    }

    #endregion // ReadUInt64

    #region WriteUInt32

    [Fact]
    public void WriteUInt32_ProducesLevelDbEncoding_WhenValueNeedsTwoBytes()
    {
        // Arrange
        List<byte> buffer = [];

        // Act
        Varint.WriteUInt32(buffer, 300);

        // Assert
        buffer.Should().Equal(0xAC, 0x02);
    }

    #endregion // WriteUInt32

    #region WriteUInt64

    [Theory]
    [InlineData(0ul)]
    [InlineData(127ul)]
    [InlineData(128ul)]
    [InlineData(4294967296ul)]
    [InlineData(ulong.MaxValue)]
    public void WriteUInt64_RoundTripsThroughRead_WhenValueIsArbitrary(ulong value)
    {
        // Arrange
        List<byte> buffer = [];

        // Act
        Varint.WriteUInt64(buffer, value);

        // Assert
        int offset = 0;
        ulong roundTripped = Varint.ReadUInt64([.. buffer], ref offset);
        roundTripped.Should().Be(value);
        offset.Should().Be(buffer.Count);
    }

    #endregion // WriteUInt64
}
