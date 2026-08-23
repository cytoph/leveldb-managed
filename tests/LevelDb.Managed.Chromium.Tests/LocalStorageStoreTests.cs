using AwesomeAssertions;
using LevelDbManaged;
using LevelDbManaged.Chromium.Tests.Helpers;
using LevelDbManaged.Format;

namespace LevelDbManaged.Chromium.Tests;

public class LocalStorageStoreTests : TempDirFixture
{
    #region PutItems

    [Fact]
    public void PutItems_MakesItemsVisibleToFreshRead_WhenStoreIsReopened()
    {
        // Arrange
        SetUpDatabase();

        using (LocalStorageStore sut = LocalStorageStore.Open(TempDir))
        {
            Dictionary<string, string> items = new()
            {
                ["theme"] = "dark",
                ["emoji"] = "😀",
            };

            // Act
            sut.PutItems("file://", items);
        }

        // Assert
        using ReadOnlyLocalStorageStore reopened = LocalStorageStore.OpenReadOnly(TempDir);
        IReadOnlyDictionary<string, string> result = reopened.GetItems("file://");
        result["theme"].Should().Be("dark");
        result["emoji"].Should().Be("😀");
    }

    [Fact]
    public void PutItems_OverwritesExistingValue_WhenScriptKeyAlreadyExists()
    {
        // Arrange
        SetUpDatabase();
        LocalStorageDbBuilder.Build(TempDir, startSequence: 1, [(LocalStorageDbBuilder.RecordKey("file://", "theme"), ChromiumString.Encode("light"))]);
        using LocalStorageStore sut = LocalStorageStore.Open(TempDir);

        // Act
        sut.PutItems("file://", new Dictionary<string, string> { ["theme"] = "dark" });

        // Assert
        sut.GetItems("file://")["theme"].Should().Be("dark");
    }

    [Fact]
    public void PutItems_WritesSingleBatch_WhenMultipleItemsAreGiven()
    {
        // Arrange
        SetUpDatabase();
        using LocalStorageStore sut = LocalStorageStore.Open(TempDir);
        Dictionary<string, string> items = new()
        {
            ["one"] = "1",
            ["two"] = "2",
            ["three"] = "3",
        };

        // Act
        sut.PutItems("file://", items);

        // Assert - one atomic log record means contiguous sequence numbers from one batch
        LevelDbRecordReader reader = new(TempDir);
        List<LevelDbRecord> records = [.. reader.ReadRecords()];
        records.Should().HaveCount(3);
        records.Select(r => r.SequenceNumber).Should().BeEquivalentTo([records[0].SequenceNumber, records[0].SequenceNumber + 1, records[0].SequenceNumber + 2]);
    }

    [Fact]
    public void PutItems_DoesNothing_WhenItemsAreEmpty()
    {
        // Arrange
        SetUpDatabase();
        using LocalStorageStore sut = LocalStorageStore.Open(TempDir);

        // Act
        sut.PutItems("file://", new Dictionary<string, string>());

        // Assert
        File.Exists(Path.Combine(TempDir, "000003.log")).Should().BeFalse();
    }

    #endregion // PutItems

    #region GetItems

    [Fact]
    public void GetItems_ReturnsOnlyRecordItems_WhenOriginHasBothMetaAndRecordKeys()
    {
        // Arrange
        SetUpDatabase();
        LocalStorageDbBuilder.Build(TempDir, startSequence: 1,
        [
            (LocalStorageDbBuilder.MetaKey("file://"), new byte[] { 0x08, 0x01 }),
            (LocalStorageDbBuilder.RecordKey("file://", "theme"), ChromiumString.Encode("dark")),
        ]);
        using LocalStorageStore sut = LocalStorageStore.Open(TempDir);

        // Act
        IReadOnlyDictionary<string, string> items = sut.GetItems("file://");

        // Assert
        items.Should().HaveCount(1);
        items["theme"].Should().Be("dark");
    }

    #endregion // GetItems

    #region Helpers

    private void SetUpDatabase()
    {
        const string manifestName = "MANIFEST-000002";
        File.WriteAllText(Path.Combine(TempDir, "CURRENT"), manifestName + "\n");

        List<byte> edit = [];
        Varint.WriteUInt32(edit, 2);
        Varint.WriteUInt64(edit, 3);
        Varint.WriteUInt32(edit, 4);
        Varint.WriteUInt64(edit, 0);

        File.WriteAllBytes(Path.Combine(TempDir, manifestName), LogWriter.Frame([.. edit], 0));
    }

    #endregion // Helpers
}
