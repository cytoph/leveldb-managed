namespace LevelDbManaged;

/// <summary>Options for opening a LevelDB database.</summary>
public sealed class LevelDbOptions
{
    /// <summary>The key comparator; null uses LevelDB's default bytewise (lexicographic) order.</summary>
    public IComparer<byte[]>? Comparator { get; set; }
}
