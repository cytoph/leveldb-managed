using System.Text;
using AwesomeAssertions;
using LevelDbManaged.Format;

namespace LevelDbManaged.Tests.Format;

public class Crc32CTests
{
    #region Compute

    [Fact]
    public void Compute_MatchesKnownVector_WhenInputIsCheckString()
    {
        // Arrange
        byte[] data = Encoding.ASCII.GetBytes("123456789");

        // Act
        uint result = Crc32C.Compute(data);

        // Assert
        result.Should().Be(0xE3069283);
    }

    [Fact]
    public void Compute_MatchesKnownVector_WhenInputIsSingleCharacter()
    {
        // Arrange
        byte[] data = Encoding.ASCII.GetBytes("a");

        // Act
        uint result = Crc32C.Compute(data);

        // Assert
        result.Should().Be(0xC1D04330);
    }

    #endregion // Compute

    #region Extend

    [Fact]
    public void Extend_EqualsSinglePassCompute_WhenDataIsSplit()
    {
        // Arrange
        byte[] head = Encoding.ASCII.GetBytes("1234");
        byte[] tail = Encoding.ASCII.GetBytes("56789");
        uint headCrc = Crc32C.Compute(head);

        // Act
        uint result = Crc32C.Extend(headCrc, tail);

        // Assert
        result.Should().Be(0xE3069283);
    }

    #endregion // Extend

    #region Mask

    [Fact]
    public void Mask_RoundTripsThroughUnmask_WhenCrcIsArbitrary()
    {
        // Arrange
        uint crc = 0xDEADBEEF;

        // Act
        uint masked = Crc32C.Mask(crc);

        // Assert
        Crc32C.Unmask(masked).Should().Be(crc);
        masked.Should().NotBe(crc);
    }

    #endregion // Mask
}
