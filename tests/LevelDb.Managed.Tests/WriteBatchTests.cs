using AwesomeAssertions;

namespace LevelDbManaged.Tests;

public class WriteBatchTests
{
    private readonly WriteBatch _sut = new();

    #region Put

    [Fact]
    public void Put_RecordsKeyAndValue_WhenCalled()
    {
        // Arrange
        byte[] key = [0x01, 0x02];
        byte[] value = [0x03];

        // Act
        _sut.Put(key, value);

        // Assert
        _sut.Count.Should().Be(1);
        _sut.Records[0].Operation.Should().Be(LevelDbOperation.Put);
        _sut.Records[0].Key.Should().Equal(key);
        _sut.Records[0].Value.Should().Equal(value);
    }

    #endregion // Put

    #region Delete

    [Fact]
    public void Delete_RecordsKeyWithNullValue_WhenCalled()
    {
        // Arrange
        byte[] key = [0xAA];

        // Act
        _sut.Delete(key);

        // Assert
        _sut.Count.Should().Be(1);
        _sut.Records[0].Operation.Should().Be(LevelDbOperation.Delete);
        _sut.Records[0].Value.Should().BeNull();
    }

    #endregion // Delete
}
