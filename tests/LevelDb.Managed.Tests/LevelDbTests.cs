using AwesomeAssertions;
using LevelDbManaged.Format;
using LevelDbManaged.Tests.Helpers;

namespace LevelDbManaged.Tests;

public class LevelDbTests : TempDirFixture
{
    #region Open

    [Fact]
    public void Open_Throws_WhenCurrentFileIsMissing()
    {
        // Act
        Action act = () => LevelDb.Open(TempDir);

        // Assert
        act.Should().Throw<FileNotFoundException>();
    }

    #endregion // Open

    #region OpenReadOnly

    [Fact]
    public void OpenReadOnly_ReturnsReadableDatabase_WhenDirectoryHasNoManifest()
    {
        // Arrange - read side is manifest-free
        WriteLogBatch("000004.log", sequence: 1, key: [0x6B], value: [0x01]);

        // Act
        using ReadOnlyLevelDb result = LevelDb.OpenReadOnly(TempDir);

        // Assert
        result.Get([0x6B]).Should().Equal(0x01);
    }

    #endregion // OpenReadOnly

    #region Write

    [Fact]
    public void Write_MakesValuesVisibleToReopen_WhenBatchIsAppended()
    {
        // Arrange
        SetUpDatabase(logNumber: 3, lastSequence: 5);

        using (LevelDb sut = LevelDb.Open(TempDir))
        {
            WriteBatch batch = new();
            batch.Put([0x6B], [0xAA]);

            // Act
            sut.Write(batch);

            // Assert - visible in the writing instance
            sut.Get([0x6B]).Should().Equal(0xAA);
        }

        // Assert - visible to a fresh read
        using ReadOnlyLevelDb reopened = LevelDb.OpenReadOnly(TempDir);
        reopened.Get([0x6B]).Should().Equal(0xAA);
    }

    [Fact]
    public void Write_UsesNextSequenceAfterExistingRecords_WhenLogAlreadyHasData()
    {
        // Arrange - manifest says lastSequence 5, but the log holds a record at sequence 20
        SetUpDatabase(logNumber: 3, lastSequence: 5);
        WriteLogBatch("000003.log", sequence: 20, key: [0x61], value: [0x01]);
        using LevelDb sut = LevelDb.Open(TempDir);
        WriteBatch batch = new();
        batch.Put([0x62], [0x02]);

        // Act
        sut.Write(batch);

        // Assert
        LevelDbRecordReader reader = new(TempDir);
        List<LevelDbRecord> records = [.. reader.ReadRecords()];
        records[^1].SequenceNumber.Should().Be(21);
    }

    [Fact]
    public void Write_PreservesExistingLogRecords_WhenAppending()
    {
        // Arrange
        SetUpDatabase(logNumber: 3, lastSequence: 1);
        WriteLogBatch("000003.log", sequence: 1, key: [0x61], value: [0x01]);
        using LevelDb sut = LevelDb.Open(TempDir);
        WriteBatch batch = new();
        batch.Put([0x62], [0x02]);

        // Act
        sut.Write(batch);

        // Assert
        using ReadOnlyLevelDb reopened = LevelDb.OpenReadOnly(TempDir);
        reopened.Get([0x61]).Should().Equal(0x01);
        reopened.Get([0x62]).Should().Equal(0x02);
    }

    [Fact]
    public void Write_AppliesDeletes_WhenBatchHoldsTombstone()
    {
        // Arrange
        SetUpDatabase(logNumber: 3, lastSequence: 1);
        WriteLogBatch("000003.log", sequence: 1, key: [0x61], value: [0x01]);
        using LevelDb sut = LevelDb.Open(TempDir);
        WriteBatch batch = new();
        batch.Delete([0x61]);

        // Act
        sut.Write(batch);

        // Assert
        sut.Get([0x61]).Should().BeNull();
    }

    [Fact]
    public void Write_DoesNothing_WhenBatchIsEmpty()
    {
        // Arrange
        SetUpDatabase(logNumber: 3, lastSequence: 1);
        using LevelDb sut = LevelDb.Open(TempDir);
        string logPath = Path.Combine(TempDir, "000003.log");

        // Act
        sut.Write(new WriteBatch());

        // Assert
        File.Exists(logPath).Should().BeFalse();
    }

    #endregion // Write

    #region Helpers

    private void SetUpDatabase(ulong logNumber, ulong lastSequence)
    {
        const string manifestName = "MANIFEST-000002";
        File.WriteAllText(Path.Combine(TempDir, "CURRENT"), manifestName + "\n");

        List<byte> edit = [];
        Varint.WriteUInt32(edit, 2);
        Varint.WriteUInt64(edit, logNumber);
        Varint.WriteUInt32(edit, 4);
        Varint.WriteUInt64(edit, lastSequence);

        File.WriteAllBytes(Path.Combine(TempDir, manifestName), LogWriter.Frame([.. edit], 0));
    }

    private void WriteLogBatch(string fileName, ulong sequence, byte[] key, byte[] value)
    {
        WriteBatch batch = new();
        batch.Put(key, value);
        string path = Path.Combine(TempDir, fileName);
        long existingLength = File.Exists(path) ? new FileInfo(path).Length : 0;
        byte[] framed = LogWriter.Frame(WriteBatchCodec.Serialize(batch, sequence), existingLength);

        using FileStream stream = new(path, FileMode.Append, FileAccess.Write);
        stream.Write(framed);
    }

    #endregion // Helpers
}
