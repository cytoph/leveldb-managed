using AwesomeAssertions;
using LevelDbManaged;
using LevelDbManaged.Chromium.Tests.Helpers;

namespace LevelDbManaged.Chromium.Tests;

public class ReadOnlyLocalStorageStoreTests : TempDirFixture
{
    #region EnumerateStorageKeys

    [Fact]
    public void EnumerateStorageKeys_YieldsAllOrigins_WhenStoreHasMetaRecords()
    {
        // Arrange
        LocalStorageDbBuilder.Build(TempDir, startSequence: 1,
        [
            (LocalStorageDbBuilder.MetaKey("https://example.com"), new byte[] { 0x08, 0x01 }),
            (LocalStorageDbBuilder.MetaKey("file://"), new byte[] { 0x08, 0x01 }),
            (LocalStorageDbBuilder.RecordKey("file://", "theme"), ChromiumString.Encode("dark")),
        ]);
        using ReadOnlyLocalStorageStore sut = CreateSut();

        // Act
        List<string> storageKeys = [.. sut.EnumerateStorageKeys()];

        // Assert
        storageKeys.Should().BeEquivalentTo("https://example.com", "file://");
    }

    #endregion // EnumerateStorageKeys

    #region GetItems

    [Fact]
    public void GetItems_ReturnsDecodedItems_WhenOriginHasRecords()
    {
        // Arrange
        LocalStorageDbBuilder.Build(TempDir, startSequence: 1,
        [
            (LocalStorageDbBuilder.RecordKey("file://", "theme"), ChromiumString.Encode("dark")),
            (LocalStorageDbBuilder.RecordKey("file://", "count"), ChromiumString.Encode("42")),
            (LocalStorageDbBuilder.RecordKey("https://other.org", "theme"), ChromiumString.Encode("light")),
        ]);
        using ReadOnlyLocalStorageStore sut = CreateSut();

        // Act
        IReadOnlyDictionary<string, string> items = sut.GetItems("file://");

        // Assert
        items.Should().HaveCount(2);
        items["theme"].Should().Be("dark");
        items["count"].Should().Be("42");
    }

    [Fact]
    public void GetItems_OmitsDeletedKeys_WhenTombstoneIsNewest()
    {
        // Arrange
        LocalStorageDbBuilder.Build(TempDir, startSequence: 1,
        [
            (LocalStorageDbBuilder.RecordKey("file://", "theme"), ChromiumString.Encode("dark")),
            (LocalStorageDbBuilder.RecordKey("file://", "theme"), null),
        ]);
        using ReadOnlyLocalStorageStore sut = CreateSut();

        // Act
        IReadOnlyDictionary<string, string> items = sut.GetItems("file://");

        // Assert
        items.Should().BeEmpty();
    }

    [Fact]
    public void GetItems_ReturnsEmpty_WhenOriginIsUnknown()
    {
        // Arrange
        LocalStorageDbBuilder.Build(TempDir, startSequence: 1, [(LocalStorageDbBuilder.RecordKey("file://", "theme"), ChromiumString.Encode("dark"))]);
        using ReadOnlyLocalStorageStore sut = CreateSut();

        // Act
        IReadOnlyDictionary<string, string> items = sut.GetItems("https://nope.example");

        // Assert
        items.Should().BeEmpty();
    }

    [Fact]
    public void GetItems_DecodesUtf16Values_WhenValueHasWideCharacters()
    {
        // Arrange
        LocalStorageDbBuilder.Build(TempDir, startSequence: 1, [(LocalStorageDbBuilder.RecordKey("file://", "emoji"), ChromiumString.Encode("😀"))]);
        using ReadOnlyLocalStorageStore sut = CreateSut();

        // Act
        IReadOnlyDictionary<string, string> items = sut.GetItems("file://");

        // Assert
        items["emoji"].Should().Be("😀");
    }

    #endregion // GetItems

    #region Helpers

    private ReadOnlyLocalStorageStore CreateSut() => new(LevelDb.OpenReadOnly(TempDir));

    #endregion // Helpers
}
