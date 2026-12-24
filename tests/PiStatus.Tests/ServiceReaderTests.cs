namespace PiStatus.Tests;

/// <summary>Finding the services set up on this Pi and saying how each is doing.</summary>
public sealed class ServiceReaderTests
{
    private const string NoTimers = "[]";

    /// <summary>Services set up here are listed with no setup; Debian's own and masked ones are left out.</summary>
    [Fact]
    public void Lists_only_the_services_set_up_on_this_pi()
    {
        var services = Read(
            user: Unit("energy.service", "/home/x/.config/systemd/user/energy.service")
                + Unit("gpg-agent.service", "/usr/lib/systemd/user/gpg-agent.service")
                + Unit("pulseaudio.service", "/home/x/.config/systemd/user/pulseaudio.service", load: "masked"),
            system: Unit("booker-run.service", "/etc/systemd/system/booker-run.service"));

        Assert.Equal([("energy", true), ("booker-run", false)], services.Select(s => (s.Name, s.IsUser)));
        Assert.Equal("About energy.service", services[0].Description);
    }

    private static IReadOnlyList<ServiceStatus> Read(string user, string system = "", string userTimers = NoTimers) =>
        new ServiceReader(new FakeCommandRunner()
            .On("systemctl --user list-units", """[{"unit":"one.service"},{"unit":"two.service"}]""")
            .On("systemctl --user show one.service two.service", user)
            .On("systemctl --user list-timers", userTimers)
            .On("systemctl list-units", """[{"unit":"three.service"}]""")
            .On("systemctl show three.service", system)
            .On("systemctl list-timers", NoTimers)).Read();

    private static string Unit(string name, string file, string load = "loaded", string active = "inactive", string sub = "dead",
        string result = "success", string since = "", string finished = "", int restarts = 0) => $"""
        Result={result}
        NRestarts={restarts}
        ExecMainExitTimestamp={finished}
        Id={name}
        Description=About {name}
        LoadState={load}
        ActiveState={active}
        SubState={sub}
        FragmentPath={file}
        ActiveEnterTimestamp={since}


        """;

    /// <summary>Each state systemd can report turns into one of four plain words.</summary>
    [Theory]
    [InlineData("active", "running", "success", "running")]
    [InlineData("activating", "start", "success", "running")]
    [InlineData("activating", "auto-restart", "exit-code", "failed")]
    [InlineData("failed", "failed", "timeout", "failed")]
    [InlineData("inactive", "dead", "exit-code", "failed")]
    [InlineData("inactive", "dead", "success", "stopped")]
    public void Says_how_a_service_is_doing(string active, string sub, string result, string expected)
    {
        var service = Assert.Single(Read(Unit("a.service", "/home/x/a.service", active: active, sub: sub, result: result)));

        Assert.Equal(expected, service.State);
    }

    /// <summary>A service that a timer starts is waiting, not stopped, and says when it runs next.</summary>
    [Fact]
    public void A_service_with_a_timer_is_waiting_for_it()
    {
        var service = Assert.Single(Read(
            Unit("fetch.service", "/home/x/fetch.service", finished: "@1798126045"),
            userTimers: """[{"next":1798187400000000,"last":1798126041000000,"unit":"other-name.timer","activates":"fetch.service"}]"""));

        Assert.Equal(("waiting", 1798187400L, 1798126045L), (service.State, service.NextRun, service.LastRun));
    }

    /// <summary>Times systemd leaves blank stay blank.</summary>
    [Fact]
    public void Says_how_long_it_has_run_and_how_often_it_restarted()
    {
        var service = Assert.Single(Read(Unit("a.service", "/home/x/a.service", active: "active", since: "@1798125051", restarts: 3)));

        Assert.Equal((1798125051L, 3, null, null), (service.Since, service.Restarts, service.LastRun, service.NextRun));
    }

    /// <summary>If systemd can't be asked, the rest of the snapshot is still worth sending.</summary>
    [Fact]
    public void Lists_nothing_when_systemd_does_not_answer() =>
        Assert.Empty(new ServiceReader(new FakeCommandRunner()).Read());
}
