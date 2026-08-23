using AwesomeAssertions;

namespace LevelDbManaged.Chromium.Tests;

public class ChromiumStringTests
{
    #region Decode

    [Fact]
    public void Decode_ReturnsString_WhenPrefixIsLatin1()
    {
        // Arrange - "café" in Latin-1 with prefix byte 1
        byte[] data = [0x01, 0x63, 0x61, 0x66, 0xE9];

        // Act
        string result = ChromiumString.Decode(data);

        // Assert
        result.Should().Be("café");
    }

    [Fact]
    public void Decode_ReturnsString_WhenPrefixIsUtf16()
    {
        // Arrange - "a€" in UTF-16 LE with prefix byte 0
        byte[] data = [0x00, 0x61, 0x00, 0xAC, 0x20];

        // Act
        string result = ChromiumString.Decode(data);

        // Assert
        result.Should().Be("a€");
    }

    [Fact]
    public void Decode_Throws_WhenPrefixIsUnknown()
    {
        // Arrange
        byte[] data = [0x02, 0x61];

        // Act
        Action act = () => ChromiumString.Decode(data);

        // Assert
        act.Should().Throw<InvalidDataException>();
    }

    [Fact]
    public void Decode_Throws_WhenDataIsEmpty()
    {
        // Act
        Action act = () => ChromiumString.Decode([]);

        // Assert
        act.Should().Throw<InvalidDataException>();
    }

    [Fact]
    public void Decode_Throws_WhenUtf16PayloadHasOddLength()
    {
        // Arrange - UTF-16 prefix byte followed by a 3-byte payload (not a whole number of UTF-16 code units)
        byte[] data = [0x00, 0x61, 0x00, 0xAC];

        // Act
        Action act = () => ChromiumString.Decode(data);

        // Assert
        act.Should().Throw<InvalidDataException>();
    }

    #endregion // Decode

    #region Encode

    [Fact]
    public void Encode_UsesLatin1Prefix_WhenAllCharactersFitOneByte()
    {
        // Act
        byte[] result = ChromiumString.Encode("café");

        // Assert
        result.Should().Equal(0x01, 0x63, 0x61, 0x66, 0xE9);
    }

    [Fact]
    public void Encode_UsesUtf16Prefix_WhenStringHasWideCharacters()
    {
        // Act
        byte[] result = ChromiumString.Encode("a€");

        // Assert
        result.Should().Equal(0x00, 0x61, 0x00, 0xAC, 0x20);
    }

    [Theory]
    [InlineData("")]
    [InlineData("plain ascii")]
    [InlineData("umlauts äöü")]
    [InlineData("mixed é€😀")]
    public void Encode_RoundTripsThroughDecode_WhenStringIsArbitrary(string value)
    {
        // Act
        byte[] encoded = ChromiumString.Encode(value);

        // Assert
        ChromiumString.Decode(encoded).Should().Be(value);
    }

    [Fact]
    public void Encode_RoundTripsThroughDecode_WhenStringContainsLoneSurrogate()
    {
        // Arrange - a lone (unpaired) high surrogate, which JS localStorage may legally contain
        string value = "a\uD800b";

        // Act
        byte[] encoded = ChromiumString.Encode(value);
        string decoded = ChromiumString.Decode(encoded);

        // Assert
        decoded.Should().Be(value);
    }

    #endregion // Encode
}
