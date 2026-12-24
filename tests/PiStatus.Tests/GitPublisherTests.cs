namespace PiStatus.Tests;

/// <summary>Publishing with real git, to a pretend GitHub in a folder.</summary>
public sealed class GitPublisherTests : IDisposable
{
    private readonly DirectoryInfo folder = Directory.CreateTempSubdirectory("pi-status-");
    private readonly ProcessRunner commands = new();

    /// <summary>Makes the pretend GitHub.</summary>
    public GitPublisherTests() => commands.Run("git", "init", "-q", "--bare", GitHub);

    private string GitHub => Path.Combine(folder.FullName, "github.git");

    /// <inheritdoc />
    public void Dispose() => folder.Delete(recursive: true);

    /// <summary>GitHub only ever holds the latest snapshot, so the repository can't grow by the day.</summary>
    [Fact]
    public void Replaces_the_last_snapshot()
    {
        Publisher(GitHub).Publish("first");
        Publisher(GitHub).Publish("second");

        Assert.Equal("second", Ask("show", "data:status.json"));
        Assert.Equal("1", Ask("rev-list", "--count", "data").Trim());
    }

    private GitPublisher Publisher(string remote) => new(commands, Path.Combine(folder.FullName, "outbox"), Path.Combine(folder.FullName, "key"), remote);

    private string Ask(params string[] arguments) => commands.Run("git", ["-C", GitHub, .. arguments]).Output;

    /// <summary>A failed push must be noticed, or the page would quietly stop updating.</summary>
    [Fact]
    public void Says_so_when_publishing_fails()
    {
        var error = Assert.Throws<InvalidOperationException>(() => Publisher(Path.Combine(folder.FullName, "missing.git")).Publish("text"));

        Assert.Contains("git push", error.Message);
        Assert.Contains("missing.git", error.Message);
    }

    /// <summary>Old snapshots don't build up on the memory card.</summary>
    [Fact]
    public void Clears_away_replaced_snapshots()
    {
        foreach (var text in (string[])["one", "two", "three"]) Publisher(GitHub).Publish(text);

        // One commit, its folder and its file.
        Assert.StartsWith("3 objects", commands.Run("git", "-C", Path.Combine(folder.FullName, "outbox"), "count-objects").Output);
    }
}
