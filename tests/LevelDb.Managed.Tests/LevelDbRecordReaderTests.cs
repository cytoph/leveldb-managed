using AwesomeAssertions;
using LevelDbManaged.Format;
using LevelDbManaged.Tests.Helpers;

namespace LevelDbManaged.Tests;

public class LevelDbRecordReaderTests : TempDirFixture
{
    private List<LevelDbRecord> Act()
    {
        LevelDbRecordReader sut = new(TempDir);

        return [.. sut.ReadRecords()];
    }

    [Fact]
    public void Constructor_Throws_WhenDirectoryDoesNotExist()
    {
        // Arrange
        string missing = Path.Combine(TempDir, "nope");

        // Act
        Action act = () => _ = new LevelDbRecordReader(missing);

        // Assert
        act.Should().Throw<DirectoryNotFoundException>();
    }

    [Fact]
    public void ReadRecords_ExpandsBatchWithIncrementingSequences_WhenLogHoldsMultiRecordBatch()
    {
        // Arrange
        WriteBatch batch = new();
        batch.Put([0x61], [0x01]);
        batch.Delete([0x62]);
        WriteLog("000003.log", WriteBatchCodec.Serialize(batch, 10));

        // Act
        List<LevelDbRecord> records = Act();

        // Assert
        records.Should().HaveCount(2);
        records[0].SequenceNumber.Should().Be(10);
        records[0].Operation.Should().Be(LevelDbOperation.Put);
        records[0].Value.Should().Equal(0x01);
        records[0].SourceFile.Should().Be("000003.log");
        records[1].SequenceNumber.Should().Be(11);
        records[1].Operation.Should().Be(LevelDbOperation.Delete);
        records[1].Value.Should().BeNull();
    }

    [Fact]
    public void ReadRecords_ReadsSstables_WhenDirectoryHoldsLdbFile()
    {
        // Arrange
        byte[] internalKey = SstableBuilder.EncodeInternalKey([0x6B], sequence: 5, LevelDbOperation.Put);
        File.WriteAllBytes(Path.Combine(TempDir, "000004.ldb"), SstableBuilder.Build([(internalKey, [0x99])], compress: false));

        // Act
        List<LevelDbRecord> records = Act();

        // Assert
        records.Should().HaveCount(1);
        records[0].Key.Should().Equal(0x6B);
        records[0].Value.Should().Equal(0x99);
        records[0].SequenceNumber.Should().Be(5);
        records[0].SourceFile.Should().Be("000004.ldb");
    }

    [Fact]
    public void ReadRecords_OrdersByFileNumber_WhenMultipleDataFilesExist()
    {
        // Arrange
        byte[] oldKey = SstableBuilder.EncodeInternalKey([0x6B], sequence: 1, LevelDbOperation.Put);
        File.WriteAllBytes(Path.Combine(TempDir, "000002.ldb"), SstableBuilder.Build([(oldKey, [0x01])], compress: false));
        WriteBatch batch = new();
        batch.Put([0x6B], [0x02]);
        WriteLog("000010.log", WriteBatchCodec.Serialize(batch, 8));

        // Act
        List<LevelDbRecord> records = Act();

        // Assert
        records.Should().HaveCount(2);
        records[0].SourceFile.Should().Be("000002.ldb");
        records[1].SourceFile.Should().Be("000010.log");
    }

    [Fact]
    public void ReadRecords_IgnoresNonDataFiles_WhenDirectoryHoldsManifestCurrentAndLock()
    {
        // Arrange
        File.WriteAllText(Path.Combine(TempDir, "CURRENT"), "MANIFEST-000001\n");
        File.WriteAllBytes(Path.Combine(TempDir, "MANIFEST-000001"), [0x01]);
        File.WriteAllBytes(Path.Combine(TempDir, "LOCK"), []);
        File.WriteAllBytes(Path.Combine(TempDir, "000005.tmp"), [0x01]);

        // Act
        List<LevelDbRecord> records = Act();

        // Assert
        records.Should().BeEmpty();
    }

    [Fact]
    public void ReadRecords_WrapsIntoCorruptionException_WhenBatchPayloadIsMalformed()
    {
        // Arrange - a valid log record whose payload is not a valid write batch
        WriteLog("000003.log", [0x01, 0x02, 0x03]);

        // Act
        Action act = () => Act();

        // Assert
        act.Should().Throw<LevelDbCorruptionException>().Which.FilePath.Should().EndWith("000003.log");
    }

    #region Helpers

    private void WriteLog(string fileName, byte[] payload) => File.WriteAllBytes(Path.Combine(TempDir, fileName), LogWriter.Frame(payload, 0));

    #endregion // Helpers
}
