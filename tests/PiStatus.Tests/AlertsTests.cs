namespace PiStatus.Tests;

/// <summary>Deciding when to send a message, over a series of runs ten minutes apart.</summary>
public sealed class AlertsTests : IDisposable
{
    private const long Start = 1_800_000_000;
    private static readonly Concern Broken = new("service booker", "booker has failed");
    private readonly DirectoryInfo folder = Directory.CreateTempSubdirectory("pi-status-");
    private readonly PretendPhone phone = new();
    private long now = Start;

    /// <inheritdoc />
    public void Dispose() => folder.Delete(recursive: true);

    /// <summary>A problem seen twice running is real. It is reported once, however long it lasts.</summary>
    [Fact]
    public void Reports_a_lasting_problem_once()
    {
        Run(Broken);
        Assert.Empty(phone.Sent);
        Run(Broken);
        Run(Broken);

        Assert.Equal(["! homepi needs attention: booker has failed"], phone.Sent);
    }

    private void Run(params Concern[] concerns)
    {
        // A new object each time, as each run is a new process.
        new Alerts(phone, Path.Combine(folder.FullName, "alerts.json")).Update(concerns, now);
        now += 600;
    }

    private sealed class PretendPhone : INotifier
    {
        public List<string> Sent { get; } = [];

        public List<string> Later { get; } = [];

        public bool IsBroken { get; set; }

        public void Send(string title, string message, bool isUrgent)
        {
            if (IsBroken) throw new HttpRequestException("ntfy is down");
            Sent.Add($"{(isUrgent ? "! " : "")}{title}: {message}");
        }

        public void SendLater(string title, string message, TimeSpan delay) => Later.Add($"{title} in {delay.TotalMinutes} min");
    }

    /// <summary>One bad reading, or a service caught restarting, isn't worth a message.</summary>
    [Fact]
    public void Ignores_a_blip()
    {
        Run(Broken);
        Run();
        Run(Broken);
        Run();

        Assert.Empty(phone.Sent);
    }

    /// <summary>Knowing it's fixed saves checking. If it breaks again, that is news again.</summary>
    [Fact]
    public void Says_when_a_problem_is_over()
    {
        Run(Broken);
        Run(Broken);
        Run();
        Run();
        Run(Broken);
        Run(Broken);

        Assert.Equal(["! homepi needs attention: booker has failed", "homepi is fixed: No longer a problem: booker has failed", "! homepi needs attention: booker has failed"], phone.Sent);
    }

    /// <summary>A message that couldn't be sent is sent next time.</summary>
    [Fact]
    public void Tries_again_after_a_failure()
    {
        Run(Broken);
        phone.IsBroken = true;
        Assert.Throws<HttpRequestException>(() => Run(Broken));
        phone.IsBroken = false;
        Run(Broken);

        Assert.Single(phone.Sent);
    }

    /// <summary>A power cut can leave half a file. Starting again is better than never sending another alert.</summary>
    [Fact]
    public void Starts_again_when_its_memory_is_damaged()
    {
        File.WriteAllText(Path.Combine(folder.FullName, "alerts.json"), "{\"Seen\":[");

        Run(Broken);
        Run(Broken);

        Assert.Single(phone.Sent);
    }

    /// <summary>
    /// While the Pi runs, it keeps putting off a message saying it has gone quiet. ntfy.sh allows 250 messages a day from
    /// one home, shared with everything else there, so it is put off every half hour and not on every run.
    /// </summary>
    [Fact]
    public void Keeps_putting_off_the_quiet_message()
    {
        for (var i = 0; i < 7; i++) Run();

        Assert.Equal(["homepi has gone quiet in 60 min", "homepi has gone quiet in 60 min", "homepi has gone quiet in 60 min"], phone.Later);
        Assert.Empty(phone.Sent);
    }

    /// <summary>After a silence long enough for that message to arrive, the Pi says it's back.</summary>
    [Fact]
    public void Says_it_is_back_after_going_quiet()
    {
        Run();
        now = Start + 3599;
        Run();
        Assert.Empty(phone.Sent);
        now = Start + 3599 + 3600;
        Run();

        Assert.Equal(["homepi is back: It was quiet for a while, and is sending updates again."], phone.Sent);
    }
}
