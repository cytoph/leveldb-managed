using System.Buffers.Binary;
using AwesomeAssertions;
using LevelDbManaged.Format;

namespace LevelDbManaged.Tests.Format;

public class BlockReaderTests
{
    private static List<(byte[] Key, byte[] Value)> Act(byte[] blockContents) => [.. BlockReader.ReadEntries(blockContents)];

    [Fact]
    public void ReadEntries_ReconstructsKeys_WhenEntriesSharePrefixes()
    {
        // Arrange - "app" -> [0x01], "apple" -> [0x02] (shared 3), "banana" -> [0x03] (shared 0, restart)
        List<byte> block = [];
        AppendEntry(block, shared: 0, keyDelta: "app"u8.ToArray(), value: [0x01]);
        AppendEntry(block, shared: 3, keyDelta: "le"u8.ToArray(), value: [0x02]);
        AppendEntry(block, shared: 0, keyDelta: "banana"u8.ToArray(), value: [0x03]);
        AppendRestarts(block, [0]);

        // Act
        List<(byte[] Key, byte[] Value)> entries = Act([.. block]);

        // Assert
        entries.Should().HaveCount(3);
        entries[0].Key.Should().Equal("app"u8.ToArray());
        entries[1].Key.Should().Equal("apple"u8.ToArray());
        entries[2].Key.Should().Equal("banana"u8.ToArray());
        entries[2].Value.Should().Equal(0x03);
    }

    [Fact]
    public void ReadEntries_YieldsNothing_WhenBlockHasNoEntries()
    {
        // Arrange
        List<byte> block = [];
        AppendRestarts(block, [0]);

        // Act
        List<(byte[] Key, byte[] Value)> entries = Act([.. block]);

        // Assert
        entries.Should().BeEmpty();
    }

    [Fact]
    public void ReadEntries_Throws_WhenSharedLengthExceedsPreviousKey()
    {
        // Arrange - first entry claims 5 shared bytes but there is no previous key
        List<byte> block = [];
        AppendEntry(block, shared: 5, keyDelta: [0x61], value: [0x01]);
        AppendRestarts(block, [0]);

        // Act
        Action act = () => Act([.. block]);

        // Assert
        act.Should().Throw<InvalidDataException>();
    }

    [Fact]
    public void ReadEntries_Throws_WhenBlockIsTooShortForRestartCount()
    {
        // Arrange
        byte[] block = [0x01, 0x02];

        // Act
        Action act = () => Act(block);

        // Assert
        act.Should().Throw<InvalidDataException>();
    }

    #region Helpers

    private static void AppendEntry(List<byte> block, uint shared, byte[] keyDelta, byte[] value)
    {
        Varint.WriteUInt32(block, shared);
        Varint.WriteUInt32(block, (uint)keyDelta.Length);
        Varint.WriteUInt32(block, (uint)value.Length);
        block.AddRange(keyDelta);
        block.AddRange(value);
    }

    private static void AppendRestarts(List<byte> block, uint[] restarts)
    {
        Span<byte> scratch = stackalloc byte[4];

        foreach (uint restart in restarts)
        {
            BinaryPrimitives.WriteUInt32LittleEndian(scratch, restart);
            block.AddRange(scratch);
        }

        BinaryPrimitives.WriteUInt32LittleEndian(scratch, (uint)restarts.Length);
        block.AddRange(scratch);
    }

    #endregion // Helpers
}
