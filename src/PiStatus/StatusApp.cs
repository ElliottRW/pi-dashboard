using System.Text.Json;

namespace PiStatus;

/// <summary>Takes a snapshot of the Pi, then prints it or publishes it locked.</summary>
/// <param name="commands">Runs the Pi's own tools.</param>
/// <param name="root">The top of the file system.</param>
/// <param name="clock">Tells the time.</param>
/// <param name="output">Where a printed snapshot goes.</param>
/// <param name="errors">Where problems are explained.</param>
public sealed class StatusApp(ICommandRunner commands, string root, TimeProvider clock, TextWriter output, TextWriter errors)
{
    private const string Usage = """
        pi-status print <data folder>                                     shows a snapshot, unlocked
        pi-status publish <data folder> <secrets folder> <repository>     locks a snapshot and publishes it
        """;

    /// <summary>Does what the command line asks.</summary>
    /// <returns>The exit code: 0 when it worked.</returns>
    public int Run(string[] arguments)
    {
        try
        {
            switch (arguments)
            {
                case ["print", var data]:
                    output.WriteLine(Take(sample => [.. HistoryIn(data).Read(), sample]));
                    return 0;
                case ["publish", var data, var secrets, var remote]:
                    Publish(data, secrets, remote);
                    return 0;
                default:
                    errors.WriteLine(Usage);
                    return 2;
            }
        }
        catch (Exception problem) when (problem is IOException or InvalidOperationException or UnauthorizedAccessException)
        {
            errors.WriteLine(problem.Message);
            return 1;
        }
    }

    private void Publish(string data, string secrets, string remote)
    {
        // Opened first, so a missing password stops the run before anything else happens.
        var snapshotLock = SnapshotLock.Open(Path.Combine(secrets, "password"), Path.Combine(data, "salt"));
        var locked = snapshotLock.Lock(Take(HistoryIn(data).Add));
        new GitPublisher(commands, Path.Combine(data, "outbox"), Path.Combine(secrets, "id_ed25519"), remote)
            .Publish(JsonSerializer.Serialize(locked, JsonSerializerOptions.Web));
    }

    private static History HistoryIn(string data) => new(Path.Combine(data, "history.json"));

    private string Take(Func<Sample, IReadOnlyList<Sample>> addToHistory)
    {
        var now = clock.GetUtcNow().ToUnixTimeSeconds();
        var firmware = new PiFirmware(commands);
        var logs = new LogReader(commands);
        // The sensors come first, before the work of reading logs can warm the Pi up.
        var (temperature, power, throttling, system) = (firmware.ReadTemperature(), firmware.ReadPower(), firmware.ReadThrottling(), new LinuxSystem(root).Read());
        return JsonSerializer.Serialize(
            new Snapshot(
                now,
                temperature,
                power,
                throttling,
                system,
                [.. new ServiceReader(commands).Read().Select(s => new ServiceReport(s, logs.ReadService(s.Name, s.IsUser)))],
                logs.ReadProblems(),
                addToHistory(Snapshot.ToSample(now, temperature, power, system))),
            JsonSerializerOptions.Web);
    }
}
