using System;
using AwesomeAssertions;
using LevelDbManaged.Format;
using LevelDbManaged.Tests.Helpers;

namespace LevelDbManaged.Tests.Format;

public class ManifestTests : TempDirFixture
{
    private ManifestState Act() => Manifest.Read(TempDir);

    [Fact]
    public void Read_ReturnsLogNumberAndLastSequence_WhenManifestHasOneEdit()
    {
        // Arrange
        WriteManifest("MANIFEST-000002", [Edit(logNumber: 3, lastSequence: 77)]);

        // Act
        ManifestState state = Act();

        // Assert
        state.LogNumber.Should().Be(3);
        state.LastSequence.Should().Be(77);
    }

    [Fact]
    public void Read_UsesLatestValues_WhenLaterEditsOverrideEarlierOnes()
    {
        // Arrange
        WriteManifest("MANIFEST-000002", [Edit(logNumber: 3, lastSequence: 10), Edit(logNumber: 9, lastSequence: 250)]);

        // Act
        ManifestState state = Act();

        // Assert
        state.LogNumber.Should().Be(9);
        state.LastSequence.Should().Be(250);
    }

    [Fact]
    public void Read_SkipsUnrelatedTags_WhenEditContainsComparatorAndFiles()
    {
        // Arrange - comparator (1), logNumber (2), nextFileNumber (3), lastSequence (4), newFile (7)
        List<byte> edit = [];
        AppendTag1Comparator(edit, "leveldb.BytewiseComparator");
        AppendVarintTag(edit, tag: 2, value: 5);
        AppendVarintTag(edit, tag: 3, value: 12);
        AppendVarintTag(edit, tag: 4, value: 99);
        AppendTag7NewFile(edit);
        WriteManifest("MANIFEST-000002", [[.. edit]]);

        // Act
        ManifestState state = Act();

        // Assert
        state.LogNumber.Should().Be(5);
        state.LastSequence.Should().Be(99);
    }

    [Fact]
    public void Read_Throws_WhenCurrentFileIsMissing()
    {
        // Act
        Action act = () => Act();

        // Assert
        act.Should().Throw<FileNotFoundException>();
    }

    [Fact]
    public void Read_Throws_WhenManifestFileDoesNotExist()
    {
        // Arrange
        File.WriteAllText(Path.Combine(TempDir, "CURRENT"), "MANIFEST-000002\n");

        // Act
        Action act = () => Act();

        // Assert
        act.Should().Throw<FileNotFoundException>();
    }

    [Fact]
    public void Read_Throws_WhenUnknownTag()
    {
        // Arrange
        List<byte> edit = [];
        AppendVarintTag(edit, tag: 2, value: 5);
        AppendVarintTag(edit, tag: 8, value: 99);
        WriteManifest("MANIFEST-000002", [[.. edit]]);

        // Act
        Action act = () => Act();

        // Assert
        act.Should().Throw<LevelDbCorruptionException>();
    }

    #region Helpers

    private void WriteManifest(string manifestName, IReadOnlyList<byte[]> edits)
    {
        File.WriteAllText(Path.Combine(TempDir, "CURRENT"), manifestName + "\n");
        List<byte> contents = [];

        foreach (byte[] edit in edits)
        {
            contents.AddRange(LogWriter.Frame(edit, contents.Count));
        }

        File.WriteAllBytes(Path.Combine(TempDir, manifestName), [.. contents]);
    }

    private static byte[] Edit(ulong logNumber, ulong lastSequence)
    {
        List<byte> edit = [];
        AppendVarintTag(edit, tag: 2, value: logNumber);
        AppendVarintTag(edit, tag: 4, value: lastSequence);

        return [.. edit];
    }

    private static void AppendVarintTag(List<byte> edit, uint tag, ulong value)
    {
        Varint.WriteUInt32(edit, tag);
        Varint.WriteUInt64(edit, value);
    }

    private static void AppendTag1Comparator(List<byte> edit, string name)
    {
        byte[] nameBytes = System.Text.Encoding.ASCII.GetBytes(name);
        Varint.WriteUInt32(edit, 1);
        Varint.WriteUInt32(edit, (uint)nameBytes.Length);
        edit.AddRange(nameBytes);
    }

    private static void AppendTag7NewFile(List<byte> edit)
    {
        Varint.WriteUInt32(edit, 7);
        Varint.WriteUInt32(edit, 0);
        Varint.WriteUInt64(edit, 7);
        Varint.WriteUInt64(edit, 4096);
        Varint.WriteUInt32(edit, 3);
        edit.AddRange([0x61, 0x62, 0x63]);
        Varint.WriteUInt32(edit, 3);
        edit.AddRange([0x78, 0x79, 0x7A]);
    }

    #endregion // Helpers
}
