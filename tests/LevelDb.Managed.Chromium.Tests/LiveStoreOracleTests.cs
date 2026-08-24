using System.Diagnostics;
using System.Text;
using System.Text.Json;
using AwesomeAssertions;
using LevelDbManaged.Chromium.Tests.Helpers;
using Microsoft.Extensions.Configuration;

namespace LevelDbManaged.Chromium.Tests;

/// <summary>
/// Opt-in acceptance test comparing the managed reader's Local Storage output against the
/// ccl_chromium_reader Python oracle on a real Chromium Local Storage store. Runs only when
/// LEVELDB_MANAGED_LIVE_STORE and LEVELDB_MANAGED_ORACLE_PYTHON are provided - as user secrets
/// of this project or as environment variables - so the suite stays green everywhere else.
/// </summary>
public class LiveStoreOracleTests : TempDirFixture
{
    private const string StoreKey = "LEVELDB_MANAGED_LIVE_STORE";
    private const string PythonKey = "LEVELDB_MANAGED_ORACLE_PYTHON";

    [Fact]
    [Trait("Category", "LiveStore")]
    public void GetItems_MatchesCclOracle_WhenReadingLiveStore()
    {
        // Arrange
        IConfigurationRoot configuration = new ConfigurationBuilder()
            .AddUserSecrets<LiveStoreOracleTests>()
            .AddEnvironmentVariables()
            .Build();

        string? liveStoreDir = configuration[StoreKey];
        string? oraclePython = configuration[PythonKey];

        Assert.SkipWhen(string.IsNullOrEmpty(liveStoreDir), $"Set {StoreKey} (user secret or environment variable) to a Chromium Local Storage leveldb directory to run this test.");
        Assert.SkipWhen(string.IsNullOrEmpty(oraclePython), $"Set {PythonKey} (user secret or environment variable) to a Python executable with ccl_chromium_reader installed to run this test.");
        Assert.SkipUnless(Directory.Exists(liveStoreDir), $"{StoreKey} points to a directory that does not exist: {liveStoreDir}");
        Assert.SkipUnless(File.Exists(oraclePython), $"{PythonKey} points to a file that does not exist: {oraclePython}");

        string snapshotDir = Path.Combine(TempDir, "snapshot");
        CopyStore(liveStoreDir!, snapshotDir);
        Dictionary<string, Dictionary<string, string>> expected = RunOracle(oraclePython!, snapshotDir);
        using ReadOnlyLocalStorageStore sut = LocalStorageStore.OpenReadOnly(snapshotDir);

        // Act
        Dictionary<string, Dictionary<string, string>> actual = new();

        foreach (string storageKey in sut.EnumerateStorageKeys())
        {
            actual[storageKey] = sut.GetItems(storageKey).ToDictionary(p => p.Key, p => p.Value);
        }

        // Assert
        actual.Should().BeEquivalentTo(expected);
    }

    #region Helpers

    private static void CopyStore(string source, string destination)
    {
        Directory.CreateDirectory(destination);

        foreach (string filePath in Directory.EnumerateFiles(source))
        {
            string fileName = Path.GetFileName(filePath);

            if (fileName is "LOCK" or "LOG" or "LOG.old")
            {
                continue;
            }

            File.Copy(filePath, Path.Combine(destination, fileName));
        }
    }

    private static Dictionary<string, Dictionary<string, string>> RunOracle(string oraclePython, string storeDir)
    {
        string scriptPath = Path.Combine(FixturePaths.RepoRoot, "tools", "dump_localstorage.py");
        ProcessStartInfo startInfo = new()
        {
            FileName = oraclePython,
#if NET
            ArgumentList = { scriptPath, storeDir },
#else
            Arguments = $"\"{scriptPath}\" \"{storeDir}\"",
#endif
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
        };
        startInfo.Environment["PYTHONIOENCODING"] = "utf-8";

        using Process process = Process.Start(startInfo)!;
        Task<string> stderrTask = process.StandardError.ReadToEndAsync();
        string output = process.StandardOutput.ReadToEnd();
        string errors = stderrTask.Result;
        process.WaitForExit();

        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException($"Oracle dump failed: {errors}");
        }

        return JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, string>>>(output)!;
    }

    #endregion // Helpers
}
