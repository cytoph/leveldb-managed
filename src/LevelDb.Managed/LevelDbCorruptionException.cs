namespace LevelDbManaged;

/// <summary>Thrown when a LevelDB file fails a checksum or structural validation.</summary>
public sealed class LevelDbCorruptionException : Exception
{
    /// <summary>The file the corruption was found in, when known.</summary>
    public string? FilePath { get; }

    /// <summary>The file offset of the corruption, or -1 when unknown.</summary>
    public long Offset { get; }

    /// <summary>Initializes a new instance of the <see cref="LevelDbCorruptionException"/> class.</summary>
    /// <param name="message">The error message that explains the reason for the exception.</param>
    public LevelDbCorruptionException(string message)
        : base(message)
    {
        Offset = -1;
    }

    /// <summary>Initializes a new instance of the <see cref="LevelDbCorruptionException"/> class with file path and offset information.</summary>
    /// <param name="message">The error message that explains the reason for the exception.</param>
    /// <param name="filePath">The path of the file where corruption was detected.</param>
    /// <param name="offset">The file offset where corruption was detected, or -1 if unknown.</param>
    public LevelDbCorruptionException(string message, string filePath, long offset)
        : base(message)
    {
        FilePath = filePath;
        Offset = offset;
    }

    /// <summary>Initializes a new instance of the <see cref="LevelDbCorruptionException"/> class with file path, offset, and inner exception information.</summary>
    /// <param name="message">The error message that explains the reason for the exception.</param>
    /// <param name="filePath">The path of the file where corruption was detected.</param>
    /// <param name="offset">The file offset where corruption was detected, or -1 if unknown.</param>
    /// <param name="innerException">The exception that is the cause of the current exception.</param>
    public LevelDbCorruptionException(string message, string filePath, long offset, Exception innerException)
        : base(message, innerException)
    {
        FilePath = filePath;
        Offset = offset;
    }

    /// <summary>Initializes a new instance of the <see cref="LevelDbCorruptionException"/> class with inner exception information, without a specific file location.</summary>
    /// <param name="message">The error message that explains the reason for the exception.</param>
    /// <param name="innerException">The exception that is the cause of the current exception.</param>
    public LevelDbCorruptionException(string message, Exception innerException)
        : base(message, innerException)
    {
        Offset = -1;
    }
}
