using System.Buffers.Binary;
using AwesomeAssertions;
using LevelDbManaged.Format;
using LevelDbManaged.Tests.Helpers;

namespace LevelDbManaged.Tests.Format;

public class SstableReaderTests : TempDirFixture
{
    private List<(byte[] InternalKey, byte[] Value)> Act(byte[] fileContents)
    {
        string path = Path.Combine(TempDir, "000005.ldb");
        File.WriteAllBytes(path, fileContents);

        return [.. SstableReader.ReadRecords(path)];
    }

    [Fact]
    public void ReadRecords_YieldsAllEntries_WhenBlockIsUncompressed()
    {
        // Arrange
        byte[] keyOne = SstableBuilder.EncodeInternalKey([0x61], sequence: 1, LevelDbOperation.Put);
        byte[] keyTwo = SstableBuilder.EncodeInternalKey([0x62], sequence: 2, LevelDbOperation.Delete);
        byte[] file = SstableBuilder.Build([(keyOne, [0x10]), (keyTwo, [])], compress: false);

        // Act
        List<(byte[] InternalKey, byte[] Value)> records = Act(file);

        // Assert
        records.Should().HaveCount(2);
        records[0].InternalKey.Should().Equal(keyOne);
        records[0].Value.Should().Equal(0x10);
        records[1].InternalKey.Should().Equal(keyTwo);
    }

    [Fact]
    public void ReadRecords_YieldsAllEntries_WhenBlockIsSnappyCompressed()
    {
        // Arrange
        byte[] key = SstableBuilder.EncodeInternalKey([0x61, 0x61, 0x61, 0x61], sequence: 9, LevelDbOperation.Put);
        byte[] value = new byte[256];
        byte[] file = SstableBuilder.Build([(key, value)], compress: true);

        // Act
        List<(byte[] InternalKey, byte[] Value)> records = Act(file);

        // Assert
        records.Should().HaveCount(1);
        records[0].Value.Should().Equal(value);
    }

    [Fact]
    public void ReadRecords_Throws_WhenBlockCrcDoesNotMatch()
    {
        // Arrange
        byte[] key = SstableBuilder.EncodeInternalKey([0x61], sequence: 1, LevelDbOperation.Put);
        byte[] file = SstableBuilder.Build([(key, [0x10])], compress: false);
        file[0] ^= 0xFF;

        // Act
        Action act = () => Act(file);

        // Assert
        act.Should().Throw<LevelDbCorruptionException>();
    }

    [Fact]
    public void ReadRecords_Throws_WhenCompressionTypeIsUnsupported()
    {
        // Arrange - build uncompressed, then set the data block's compression byte to 2 (unknown type)
        // and re-fix the trailer CRC so only the compression check can fail
        byte[] key = SstableBuilder.EncodeInternalKey([0x61], sequence: 1, LevelDbOperation.Put);
        byte[] file = SstableBuilder.Build([(key, [0x10])], compress: false);
        int dataBlockLength = FindFirstBlockLength(file);
        file[dataBlockLength] = 2;
        byte[] storedWithType = file.AsSpan(0, dataBlockLength + 1).ToArray();
        uint maskedCrc = Crc32C.Mask(Crc32C.Compute(storedWithType));
        BinaryPrimitives.WriteUInt32LittleEndian(file.AsSpan(dataBlockLength + 1), maskedCrc);

        // Act
        Action act = () => Act(file);

        // Assert
        act.Should().Throw<LevelDbCorruptionException>().WithMessage("*compression*");
    }

    [Fact]
    public void ReadRecords_Throws_WhenFileIsShorterThanFooter()
    {
        // Arrange
        byte[] file = new byte[10];

        // Act
        Action act = () => Act(file);

        // Assert
        act.Should().Throw<LevelDbCorruptionException>();
    }

    #region Helpers

    private static int FindFirstBlockLength(byte[] file)
    {
        // The builder writes a single data block at offset 0; its handle is the only index entry.
        BlockHandle dataHandle = default;

        foreach ((byte[] _, byte[] handleBytes) in BlockReader.ReadEntries(ExtractIndexBlock(file)))
        {
            int handleOffset = 0;
            dataHandle = BlockHandle.Parse(handleBytes, ref handleOffset);
        }

        return (int)dataHandle.Size;
    }

    private static byte[] ExtractIndexBlock(byte[] file)
    {
        (BlockHandle _, BlockHandle indexHandle) = TableFooter.Parse(file.AsSpan(file.Length - 48, 48));

        return file.AsSpan((int)indexHandle.Offset, (int)indexHandle.Size).ToArray();
    }

    #endregion // Helpers
}
