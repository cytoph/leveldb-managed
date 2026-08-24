using System.Text.Json;
using AwesomeAssertions;
using LevelDbManaged.Chromium.Tests.Helpers;

namespace LevelDbManaged.Chromium.Tests;

public class ChromiumFixtureTests
{
    [Fact]
    public void GetItems_MatchesCclOracle_WhenReadingChromiumAuthoredFixture()
    {
        // Arrange
        string fixtureDir = FixturePaths.Fixture("chromium-localstorage");
        string expectedJson = File.ReadAllText(FixturePaths.Fixture("chromium-localstorage.expected.json"));
        Dictionary<string, Dictionary<string, string>> expected = JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, string>>>(expectedJson)!;
        using ReadOnlyLocalStorageStore sut = LocalStorageStore.OpenReadOnly(fixtureDir);

        // Act
        Dictionary<string, Dictionary<string, string>> actual = new();

        foreach (string storageKey in sut.EnumerateStorageKeys())
        {
            actual[storageKey] = sut.GetItems(storageKey).ToDictionary(p => p.Key, p => p.Value);
        }

        // Assert
        actual.Should().BeEquivalentTo(expected);
    }
}
