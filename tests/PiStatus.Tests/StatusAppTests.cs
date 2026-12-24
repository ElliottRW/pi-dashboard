using System.Text.Json;

namespace PiStatus.Tests;

/// <summary>The whole app, with a pretend Pi underneath it.</summary>
public sealed class StatusAppTests : IDisposable
{
    private readonly DirectoryInfo folder = Directory.CreateTempSubdirectory("pi-status-");
    private readonly StringWriter output = new();
    private readonly StringWriter errors = new();
    private readonly FakeCommandRunner commands = new FakeCommandRunner()
        .On("measure_temp", "temp=47.2'C")
        .On("systemctl --user list-units", """[{"unit":"energy.service"}]""")
        .On("systemctl --user show", "Id=energy.service\nDescription=Energy\nLoadState=loaded\nFragmentPath=/home/x/energy.service\nActiveState=active\nSubState=running\nResult=success\nNRestarts=0\nActiveEnterTimestamp=@100\nExecMainExitTimestamp=\n")
        .On("_SYSTEMD_USER_UNIT=energy.service", """{"MESSAGE":"Synced","PRIORITY":"6","__REALTIME_TIMESTAMP":"100000000"}""")
        .On("-p 0..3", """{"MESSAGE":"Disk trouble","PRIORITY":"3","SYSLOG_IDENTIFIER":"kernel","__REALTIME_TIMESTAMP":"100000000"}""");

    private string Data => Path.Combine(folder.FullName, "data");

    /// <inheritdoc />
    public void Dispose() => folder.Delete(recursive: true);

    /// <summary>Printing shows the whole snapshot unlocked, without sending or saving anything.</summary>
    [Fact]
    public void Print_shows_the_snapshot()
    {
        Assert.Equal(0, Run("print", Data));

        var snapshot = JsonDocument.Parse(output.ToString()).RootElement;
        Assert.Equal(1_800_000_000, snapshot.GetProperty("generatedAt").GetInt64());
        Assert.Equal(47.2, snapshot.GetProperty("temperature").GetDouble());
        Assert.Equal("energy", snapshot.GetProperty("services")[0].GetProperty("service").GetProperty("name").GetString());
        Assert.Equal("Synced", snapshot.GetProperty("services")[0].GetProperty("logs")[0].GetProperty("message").GetString());
        Assert.Equal("kernel", snapshot.GetProperty("problems")[0].GetProperty("source").GetString());
        Assert.Equal(47.2, snapshot.GetProperty("history")[0].GetProperty("temperature").GetDouble());
        Assert.False(Directory.Exists(Data));
        Assert.DoesNotContain(commands.Commands, c => c.StartsWith("git"));
    }

    private int Run(params string[] arguments) =>
        new StatusApp(commands, folder.FullName, new FixedClock(), output, errors, _ => throw new InvalidOperationException("No message should be sent")).Run(arguments);

    private sealed class PretendPhone : INotifier
    {
        public List<string> Messages { get; } = [];

        public bool IsBroken { get; set; }

        public void Send(string title, string message, bool isUrgent) => Messages.Add(title);

        public void SendLater(string title, string message, TimeSpan delay)
        {
            if (IsBroken) throw new HttpRequestException("ntfy is down");
            Messages.Add($"later: {title}");
        }
    }

    private sealed class FixedClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => DateTimeOffset.FromUnixTimeSeconds(1_800_000_000);
    }

    /// <summary>What reaches GitHub is locked: no reading, service name or log line can be read in it.</summary>
    [Fact]
    public void Publish_sends_only_locked_data()
    {
        var (secrets, github) = (Path.Combine(folder.FullName, "secrets"), Path.Combine(folder.FullName, "github.git"));
        Directory.CreateDirectory(secrets);
        File.WriteAllText(Path.Combine(secrets, "password"), "four random words here");
        var git = new ProcessRunner();
        git.Run("git", "init", "-q", "--bare", github);
        var app = new StatusApp(new GitForReal(commands, git), folder.FullName, new FixedClock(), output, errors, _ => throw new InvalidOperationException("No topic was given"));

        Assert.Equal((0, ""), (app.Run(["publish", Data, secrets, github]), errors.ToString()));

        var published = git.Run("git", "-C", github, "show", "data:status.json").Output;
        Assert.Equal(["salt", "iter", "iv", "ct"], JsonDocument.Parse(published).RootElement.EnumerateObject().Select(p => p.Name));
        Assert.Equal(47.2, Assert.Single(new History(Path.Combine(Data, "history.json")).Read()).Temperature);
        Assert.Equal("", output.ToString());
    }

    /// <summary>With a topic saved, a service that stays broken reaches the phone, after the page has been updated.</summary>
    [Fact]
    public void Publish_sends_alerts_to_the_saved_topic()
    {
        var (secrets, github, phone) = (Path.Combine(folder.FullName, "secrets"), Path.Combine(folder.FullName, "github.git"), new PretendPhone());
        Directory.CreateDirectory(secrets);
        File.WriteAllText(Path.Combine(secrets, "password"), "four random words here");
        File.WriteAllText(Path.Combine(secrets, "ntfy-topic"), "secret-topic\n");
        var git = new ProcessRunner();
        git.Run("git", "init", "-q", "--bare", github);
        var hot = new FakeCommandRunner().On("measure_temp", "temp=84.0'C");
        var app = new StatusApp(new GitForReal(hot, git), folder.FullName, new FixedClock(), output, errors, topic => topic == "secret-topic" ? phone : throw new ArgumentException(topic));

        Assert.Equal(0, app.Run(["publish", Data, secrets, github]));
        Assert.Equal(["later: homepi has gone quiet"], phone.Messages);
        Assert.Equal(0, app.Run(["publish", Data, secrets, github]));
        Assert.Equal(["later: homepi has gone quiet", "homepi needs attention"], phone.Messages);

        phone.IsBroken = true;
        File.Delete(Path.Combine(Data, "alerts.json"));
        Assert.Equal(1, app.Run(["publish", Data, secrets, github]));
        Assert.Contains("ntfy is down", errors.ToString());
    }

    /// <summary>The page is told what is wrong, so it and the alerts always agree.</summary>
    [Fact]
    public void The_snapshot_says_what_needs_attention()
    {
        new StatusApp(new FakeCommandRunner().On("measure_temp", "temp=84.0'C"), folder.FullName, new FixedClock(), output, errors, _ => new PretendPhone()).Run(["print", Data]);

        Assert.Equal("Running hot at 84 °C", JsonDocument.Parse(output.ToString()).RootElement.GetProperty("concerns")[0].GetProperty("message").GetString());
    }

    /// <summary>A problem ends the run with a plain sentence and a failing exit code, which systemd then reports.</summary>
    [Fact]
    public void Explains_what_went_wrong()
    {
        Assert.Equal(1, Run("publish", Data, Path.Combine(folder.FullName, "no-secrets"), "nowhere"));

        Assert.Contains("no-secrets", errors.ToString());
        Assert.DoesNotContain("   at ", errors.ToString());
    }

    /// <summary>Anything it doesn't understand gets the instructions, including through the real entry point.</summary>
    [Fact]
    public void Shows_how_to_use_it()
    {
        Assert.Equal(2, Run("dance"));
        Assert.Contains("pi-status publish", errors.ToString());
        Assert.Equal(2, Program.Main([]));
    }

    private sealed class GitForReal(ICommandRunner pretend, ICommandRunner real) : ICommandRunner
    {
        public CommandResult Run(string program, params string[] arguments) => (program == "git" ? real : pretend).Run(program, arguments);
    }
}
