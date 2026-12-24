namespace PiStatus.Tests;

/// <summary>Keeping a week of readings for the charts.</summary>
public sealed class HistoryTests : IDisposable
{
    private const long Now = 1_800_000_000;
    private readonly DirectoryInfo folder = Directory.CreateTempSubdirectory("pi-status-");

    private string FilePath => Path.Combine(folder.FullName, "data", "history.json");

    /// <inheritdoc />
    public void Dispose() => folder.Delete(recursive: true);

    /// <summary>Readings survive from one run to the next.</summary>
    [Fact]
    public void Remembers_earlier_readings()
    {
        new History(FilePath).Add(At(Now - 600));
        new History(FilePath).Add(At(Now));

        Assert.Equal([At(Now - 600), At(Now)], new History(FilePath).Read());
    }

    private static Sample At(long time) => new(time, 47.2, 1.5, 3, 12);

    /// <summary>The file stops growing after a week, to be kind to the memory card.</summary>
    [Fact]
    public void Forgets_readings_older_than_a_week()
    {
        const long week = 7 * 24 * 60 * 60;
        var history = new History(FilePath);
        history.Add(At(Now - week - 1));
        history.Add(At(Now - week));

        Assert.Equal([At(Now - week), At(Now)], history.Add(At(Now)));
    }

    /// <summary>A power cut can leave half a file. Losing the charts is better than never reporting again.</summary>
    [Fact]
    public void Starts_again_when_the_file_is_damaged()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        File.WriteAllText(FilePath, "[{\"At\":18");

        Assert.Equal([At(Now)], new History(FilePath).Add(At(Now)));
    }
}
