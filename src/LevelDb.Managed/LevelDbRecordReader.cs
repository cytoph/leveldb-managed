using System.Globalization;
using System.Text.RegularExpressions;
using LevelDbManaged.Format;

namespace LevelDbManaged;

/// <summary>Streams every record of a LevelDB directory in file order, without merge semantics - the forensic raw layer.</summary>
public sealed partial class LevelDbRecordReader
{
#if NET
    [GeneratedRegex(@"^\d{6}\.(ldb|log|sst)$")]
    private static partial Regex DataFileRegex();
#else
    private static readonly Regex s_dataFileRegex = new(@"^\d{6}\.(ldb|log|sst)$", RegexOptions.Compiled);

    private static Regex DataFileRegex() => s_dataFileRegex;
#endif

    private readonly string _directory;

    /// <summary>Creates a reader over the given LevelDB directory.</summary>
    public LevelDbRecordReader(string directory)
    {
        if (!Directory.Exists(directory)) throw new DirectoryNotFoundException($"LevelDB directory not found: {directory}");

        _directory = directory;
    }

    /// <summary>Reads every record of every data file (.log, .ldb, .sst), in ascending file-number order.</summary>
    public IEnumerable<LevelDbRecord> ReadRecords()
    {
        List<string> dataFiles = [];

        foreach (string filePath in Directory.EnumerateFiles(_directory))
        {
            string fileName = Path.GetFileName(filePath);

            if (DataFileRegex().IsMatch(fileName))
            {
                dataFiles.Add(filePath);
            }
        }

        dataFiles.Sort((left, right) => FileNumber(left).CompareTo(FileNumber(right)));

        foreach (string filePath in dataFiles)
        {
            IEnumerable<LevelDbRecord> fileRecords = filePath.EndsWith(".log", StringComparison.Ordinal) ? ReadLogRecords(filePath) : ReadSstableRecords(filePath);

            foreach (LevelDbRecord record in fileRecords)
            {
                yield return record;
            }
        }
    }

    private static IEnumerable<LevelDbRecord> ReadLogRecords(string filePath)
    {
        string fileName = Path.GetFileName(filePath);

        foreach (LogRecord logRecord in LogReader.ReadRecords(filePath))
        {
            ulong sequence;
            IReadOnlyList<BatchRecord> batchRecords;

            try
            {
                (sequence, batchRecords) = WriteBatchCodec.Parse(logRecord.Payload);
            }
            catch (InvalidDataException exception)
            {
                throw new LevelDbCorruptionException("Invalid write batch payload in log record.", filePath, logRecord.Offset, exception);
            }

            for (int index = 0; index < batchRecords.Count; index++)
            {
                BatchRecord batchRecord = batchRecords[index];

                yield return new LevelDbRecord(batchRecord.Key, batchRecord.Value, sequence + (ulong)index, batchRecord.Operation, fileName);
            }
        }
    }

    private static IEnumerable<LevelDbRecord> ReadSstableRecords(string filePath)
    {
        string fileName = Path.GetFileName(filePath);

        foreach ((byte[] internalKeyBytes, byte[] value) in SstableReader.ReadRecords(filePath))
        {
            byte[] userKey;
            ulong sequence;
            LevelDbOperation operation;

            try
            {
                (userKey, sequence, operation) = InternalKey.Parse(internalKeyBytes);
            }
            catch (InvalidDataException exception)
            {
                throw new LevelDbCorruptionException("Invalid internal key in sstable.", filePath, -1, exception);
            }

            yield return new LevelDbRecord(userKey, operation == LevelDbOperation.Delete ? null : value, sequence, operation, fileName);
        }
    }

    private static ulong FileNumber(string filePath) => ulong.Parse(Path.GetFileNameWithoutExtension(filePath), CultureInfo.InvariantCulture);
}
