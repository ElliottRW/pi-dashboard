namespace PiStatus.Tests;

/// <summary>Running real programs.</summary>
public sealed class ProcessRunnerTests
{
    /// <summary>Everything a program says and its exit code come back, and arguments arrive unchanged.</summary>
    [Fact]
    public void Returns_what_the_program_said()
    {
        var result = new ProcessRunner().Run("/bin/sh", "-c", "echo \"$1\"; echo oops >&2; exit 3", "sh", "two words; $HOME");

        Assert.Equal(new CommandResult(3, "two words; $HOME\n", "oops\n"), result);
        Assert.False(result.Succeeded);
    }

    /// <summary>A missing program is a failed result, so one absent tool can't stop the snapshot.</summary>
    [Fact]
    public void A_missing_program_is_a_failure()
    {
        var result = new ProcessRunner().Run("no-such-program");

        Assert.Equal(127, result.ExitCode);
        Assert.Contains("no-such-program", result.Error);
    }

    /// <summary>A program that hangs is stopped, so it can't pile up run after run.</summary>
    [Fact]
    public void Stops_a_program_that_hangs()
    {
        var result = new ProcessRunner(TimeSpan.FromMilliseconds(200)).Run("/bin/sleep", "30");

        Assert.Equal(124, result.ExitCode);
        Assert.Contains("took too long", result.Error);
    }
}
