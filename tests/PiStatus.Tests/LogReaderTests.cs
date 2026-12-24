namespace PiStatus.Tests;

/// <summary>Reading services' logs and the Pi's recent problems from the journal.</summary>
public sealed class LogReaderTests
{
    /// <summary>Lines come back oldest first with their time and importance (3 is an error, 6 is ordinary).</summary>
    [Fact]
    public void Reads_a_services_log()
    {
        var commands = new FakeCommandRunner().On("journalctl", Line("Fetching", 6, 100) + Line("It broke", 3, 101));

        Assert.Equal([new LogLine(100, 6, "Fetching"), new LogLine(101, 3, "It broke")], new LogReader(commands).ReadService("energy", isUser: true));
        // USER_UNIT is where systemd writes about a service: that it started, or why it failed.
        Assert.Contains("_SYSTEMD_USER_UNIT=energy.service + USER_UNIT=energy.service", Assert.Single(commands.Commands));
    }

    /// <summary>System services keep their logs under a different name.</summary>
    [Fact]
    public void Reads_a_system_services_log()
    {
        var commands = new FakeCommandRunner().On("-u booker-run.service", Line("Booked", 6, 100));

        Assert.Equal("Booked", Assert.Single(new LogReader(commands).ReadService("booker-run", isUser: false)).Message);
    }

    private static string Line(string message, int priority, long seconds, string source = "app") =>
        RawLine($"\"{message}\"", priority, seconds, source);

    private static string RawLine(string message, int priority, long seconds, string source = "app") =>
        $$"""{"MESSAGE":{{message}},"PRIORITY":"{{priority}}","SYSLOG_IDENTIFIER":"{{source}}","__REALTIME_TIMESTAMP":"{{seconds}}000001"}""" + "\n";

    /// <summary>The journal stores unusual text as a list of bytes, and leaves fields out when they don't apply.</summary>
    [Theory]
    [InlineData("[27,91,51,49,109,82,101,100,27,91,48,109]", "Red")]
    [InlineData("\"\\u001b[1mBold\\u001b[0m text\"", "Bold text")]
    [InlineData("null", "(nothing readable)")]
    public void Tidies_awkward_messages(string message, string expected)
    {
        var commands = new FakeCommandRunner().On("journalctl", RawLine(message, 6, 100));

        Assert.Equal(expected, Assert.Single(new LogReader(commands).ReadService("a", isUser: true)).Message);
    }

    /// <summary>A line with no importance is an ordinary one.</summary>
    [Fact]
    public void Copes_with_missing_fields()
    {
        var commands = new FakeCommandRunner().On("journalctl", """{"MESSAGE":"Hi","__REALTIME_TIMESTAMP":"100000000"}""");

        Assert.Equal(new LogLine(100, 6, "Hi"), Assert.Single(new LogReader(commands).ReadService("a", isUser: true)));
    }

    /// <summary>One enormous line can't swell the download.</summary>
    [Fact]
    public void Shortens_very_long_lines()
    {
        var commands = new FakeCommandRunner().On("journalctl", Line(new string('x', 5000), 6, 100));

        Assert.Equal(new string('x', 500) + "…", Assert.Single(new LogReader(commands).ReadService("a", isUser: true)).Message);
    }

    /// <summary>One noisy program becomes one row with a count, so it can't hide the others. Errors come first.</summary>
    [Fact]
    public void Groups_recent_problems_by_program()
    {
        var commands = new FakeCommandRunner()
            .On("-p 0..3 --since -24h", Line("Disk trouble", 3, 50, "kernel"))
            .On("-p 4..4 --since -1h", Line("Dropped 1", 4, 100, "avahi") + Line("Odd", 4, 101, "sudo") + Line("Dropped 2", 4, 102, "avahi"));

        Assert.Equal(
            [
                new Problem("kernel", IsError: true, 1, 50, "Disk trouble"),
                new Problem("avahi", IsError: false, 2, 102, "Dropped 2"),
                new Problem("sudo", IsError: false, 1, 101, "Odd"),
            ],
            new LogReader(commands).ReadProblems());
    }
}
