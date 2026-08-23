namespace LevelDbManaged.Format;

internal readonly record struct ManifestState(ulong LogNumber, ulong LastSequence);

internal static class Manifest
{
    public static ManifestState Read(string directory)
    {
        string currentPath = Path.Combine(directory, "CURRENT");
        string manifestName = File.ReadAllText(currentPath).TrimEnd('\r', '\n');
        string manifestPath = Path.Combine(directory, manifestName);
        if (!File.Exists(manifestPath)) throw new FileNotFoundException("Manifest file named by CURRENT does not exist.", manifestPath);

        ulong logNumber = 0;
        ulong lastSequence = 0;

        foreach (LogRecord record in LogReader.ReadRecords(manifestPath))
        {
            try
            {
                ApplyVersionEdit(record.Payload, ref logNumber, ref lastSequence);
            }
            catch (InvalidDataException exception)
            {
                throw new LevelDbCorruptionException("Invalid version edit in manifest.", manifestPath, record.Offset, exception);
            }
        }

        return new ManifestState(logNumber, lastSequence);
    }

    private static void ApplyVersionEdit(byte[] payload, ref ulong logNumber, ref ulong lastSequence)
    {
        int offset = 0;

        while (offset < payload.Length)
        {
            uint tag = Varint.ReadUInt32(payload, ref offset);

            switch (tag)
            {
                case 1:
                    SkipLengthPrefixed(payload, ref offset);

                    break;

                case 2:
                    logNumber = Varint.ReadUInt64(payload, ref offset);

                    break;

                case 3:
                    _ = Varint.ReadUInt64(payload, ref offset);

                    break;

                case 4:
                    lastSequence = Varint.ReadUInt64(payload, ref offset);

                    break;

                case 5:
                    _ = Varint.ReadUInt32(payload, ref offset);
                    SkipLengthPrefixed(payload, ref offset);

                    break;

                case 6:
                    _ = Varint.ReadUInt32(payload, ref offset);
                    _ = Varint.ReadUInt64(payload, ref offset);

                    break;

                case 7:
                    _ = Varint.ReadUInt32(payload, ref offset);
                    _ = Varint.ReadUInt64(payload, ref offset);
                    _ = Varint.ReadUInt64(payload, ref offset);
                    SkipLengthPrefixed(payload, ref offset);
                    SkipLengthPrefixed(payload, ref offset);

                    break;

                case 9:
                    _ = Varint.ReadUInt64(payload, ref offset);

                    break;

                default:
                    throw new InvalidDataException($"Unknown version edit tag {tag}.");
            }
        }
    }

    private static void SkipLengthPrefixed(ReadOnlySpan<byte> payload, ref int offset)
    {
        uint length = Varint.ReadUInt32(payload, ref offset);
        if (offset + length > payload.Length) throw new InvalidDataException("Length-prefixed field extends past the end of the version edit.");

        offset += (int)length;
    }
}
