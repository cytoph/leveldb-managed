using AwesomeAssertions;
using LevelDbManaged.Format;
using LevelDbManaged.Tests.Helpers;

namespace LevelDbManaged.Tests;

public class ReadOnlyLevelDbTests : TempDirFixture
{
    #region Get

    [Fact]
    public void Get_ReturnsNewestValue_WhenKeyWasOverwrittenAcrossFiles()
    {
        // Arrange - old value in an sstable, newer value in the log
        byte[] oldKey = SstableBuilder.EncodeInternalKey([0x6B], sequence: 1, LevelDbOperation.Put);
        File.WriteAllBytes(Path.Combine(TempDir, "000002.ldb"), SstableBuilder.Build([(oldKey, [0x01])], compress: false));
        WriteLogBatch("000004.log", sequence: 9, put: ([0x6B], [0x02]));
        using ReadOnlyLevelDb sut = CreateSut();

        // Act
        byte[]? result = sut.Get([0x6B]);

        // Assert
        result.Should().Equal(0x02);
    }

    [Fact]
    public void Get_ReturnsNull_WhenKeyWasDeletedByNewerRecord()
    {
        // Arrange
        WriteLogBatch("000004.log", sequence: 1, put: ([0x6B], [0x01]));
        WriteLogDelete("000006.log", sequence: 2, key: [0x6B]);
        using ReadOnlyLevelDb sut = CreateSut();

        // Act
        byte[]? result = sut.Get([0x6B]);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public void Get_ReturnsNull_WhenKeyNeverExisted()
    {
        // Arrange
        WriteLogBatch("000004.log", sequence: 1, put: ([0x6B], [0x01]));
        using ReadOnlyLevelDb sut = CreateSut();

        // Act
        byte[]? result = sut.Get([0xFF]);

        // Assert
        result.Should().BeNull();
    }

    #endregion // Get

    #region Enumerate

    [Fact]
    public void Enumerate_YieldsLiveEntriesInKeyOrder_WhenStoreHasMixedHistory()
    {
        // Arrange
        WriteLogBatch("000004.log", sequence: 1, put: ([0x62], [0x02]));
        WriteLogBatch("000006.log", sequence: 2, put: ([0x61], [0x01]));
        WriteLogDelete("000008.log", sequence: 3, key: [0x62]);
        using ReadOnlyLevelDb sut = CreateSut();

        // Act
        List<KeyValuePair<byte[], byte[]>> entries = [.. sut.Enumerate()];

        // Assert
        entries.Should().HaveCount(1);
        entries[0].Key.Should().Equal(0x61);
    }

    [Fact]
    public void Enumerate_UsesCustomOrder_WhenComparatorIsProvided()
    {
        // Arrange - reverse bytewise order
        WriteLogBatch("000004.log", sequence: 1, put: ([0x61], [0x01]));
        WriteLogBatch("000006.log", sequence: 2, put: ([0x62], [0x02]));
        LevelDbOptions options = new() { Comparator = Comparer<byte[]>.Create((left, right) => right.AsSpan().SequenceCompareTo(left)) };
        using ReadOnlyLevelDb sut = new ReadOnlyLevelDb(TempDir, options);

        // Act
        List<KeyValuePair<byte[], byte[]>> entries = [.. sut.Enumerate()];

        // Assert
        entries[0].Key.Should().Equal(0x62);
        entries[1].Key.Should().Equal(0x61);
    }

    #endregion // Enumerate

    #region Helpers

    private ReadOnlyLevelDb CreateSut() => new(TempDir, null);

    private void WriteLogBatch(string fileName, ulong sequence, (byte[] Key, byte[] Value) put)
    {
        WriteBatch batch = new();
        batch.Put(put.Key, put.Value);

        File.WriteAllBytes(Path.Combine(TempDir, fileName), LogWriter.Frame(WriteBatchCodec.Serialize(batch, sequence), 0));
    }

    private void WriteLogDelete(string fileName, ulong sequence, byte[] key)
    {
        WriteBatch batch = new();
        batch.Delete(key);

        File.WriteAllBytes(Path.Combine(TempDir, fileName), LogWriter.Frame(WriteBatchCodec.Serialize(batch, sequence), 0));
    }

    #endregion // Helpers
}
