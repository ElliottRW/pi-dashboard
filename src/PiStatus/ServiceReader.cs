using System.Globalization;
using System.Text.Json;

namespace PiStatus;

/// <summary>Asks systemd about the services that were set up on this Pi, as opposed to Debian's own.</summary>
/// <param name="commands">Runs <c>systemctl</c>.</param>
public sealed class ServiceReader(ICommandRunner commands)
{
    // Debian's own units live in /usr/lib. These are the places people put theirs.
    private static readonly string[] OwnFolders = ["/home/", "/etc/systemd/"];

    /// <summary>Every service set up here, the user's own first.</summary>
    public IReadOnlyList<ServiceStatus> Read() => [.. Read(isUser: true), .. Read(isUser: false)];

    private IEnumerable<ServiceStatus> Read(bool isUser)
    {
        var names = List(isUser, "list-units", "--type=service").Select(u => u.GetProperty("unit").GetString()!);
        var nextRuns = List(isUser, "list-timers")
            .Where(t => t.GetProperty("next").ValueKind == JsonValueKind.Number)
            .ToLookup(t => t.GetProperty("activates").GetString(), t => t.GetProperty("next").GetInt64() / 1_000_000);
        return Ask(isUser, ["show", .. names, "--timestamp=unix",
                "-p", "Id,Description,LoadState,FragmentPath,ActiveState,SubState,Result,NRestarts,ActiveEnterTimestamp,ExecMainExitTimestamp"])
            .Split("\n\n", StringSplitOptions.RemoveEmptyEntries)
            .Select(Properties)
            .Where(p => p["LoadState"] == "loaded" && OwnFolders.Any(f => p["FragmentPath"].StartsWith(f, StringComparison.Ordinal)))
            .Select(p => new ServiceStatus(
                p["Id"].Replace(".service", ""),
                p["Description"],
                isUser,
                State(p, hasTimer: nextRuns.Contains(p["Id"])),
                Time(p["ActiveEnterTimestamp"]),
                Time(p["ExecMainExitTimestamp"]),
                nextRuns[p["Id"]].Select(next => (long?)next).Min(),
                int.Parse(p["NRestarts"], CultureInfo.InvariantCulture)));
    }

    // A service that keeps crashing spends most of its time waiting to be restarted, which systemd calls "activating".
    private static string State(Dictionary<string, string> unit, bool hasTimer) => unit switch
    {
        { } u when u["ActiveState"] == "failed" || u["SubState"] == "auto-restart" => "failed",
        { } u when u["ActiveState"] != "inactive" => "running",
        { } u when u["Result"] != "success" => "failed",
        _ => hasTimer ? "waiting" : "stopped",
    };

    private static long? Time(string text) => text.StartsWith('@') ? long.Parse(text.AsSpan(1), CultureInfo.InvariantCulture) : null;

    private static Dictionary<string, string> Properties(string unit) =>
        unit.Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(line => line.Split('=', 2)).ToDictionary(p => p[0], p => p[1]);

    private List<JsonElement> List(bool isUser, params string[] question) =>
        Ask(isUser, [.. question, "--all", "--output=json"]) is { Length: > 0 } reply ? JsonSerializer.Deserialize<List<JsonElement>>(reply)! : [];

    private string Ask(bool isUser, string[] arguments) =>
        commands.Run("systemctl", isUser ? ["--user", .. arguments] : arguments).Output;
}
