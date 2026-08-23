namespace LevelDbManaged;

/// <summary>The operation a LevelDB record represents.</summary>
public enum LevelDbOperation
{
    /// <summary>A deletion tombstone.</summary>
    Delete = 0,

    /// <summary>A key/value insertion or update.</summary>
    Put = 1,
}
