namespace LevelDbManaged.Chromium.Tests.Helpers;

public abstract class TempDirFixture : IDisposable
{
    protected string TempDir { get; }

    protected TempDirFixture()
    {
        TempDir = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        Directory.CreateDirectory(TempDir);
    }

    public void Dispose()
    {
        Directory.Delete(TempDir, recursive: true);
        GC.SuppressFinalize(this);
    }
}
