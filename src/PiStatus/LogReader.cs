using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace PiStatus;

/// <summary>Reads the system journal, where every service's log ends up.</summary>
/// <param name="commands">Runs <c>journalctl</c>.</param>
public sealed class LogReader(ICommandRunner commands)
{
    private static readonly Regex Colours = new(@"\x1b\[[\d;]*[A-Za-z]");
    private const string LinesPerService = "80";
    private const string MostProblems = "3000";
    private const int LongestLine = 500;

    /// <summary>The latest lines about one service, oldest first.</summary>
    /// <param name="name">The service's name, without <c>.service</c>.</param>
    /// <param name="isUser">Whether it belongs to the user rather than the whole system.</param>
    public IReadOnlyList<LogLine> ReadService(string name, bool isUser)
    {
        string[] service = isUser ? [$"_SYSTEMD_USER_UNIT={name}.service", "+", $"USER_UNIT={name}.service"] : ["-u", $"{name}.service"];
        return [.. Ask(["-n", LinesPerService, .. service]).Select(e => e.Line)];
    }

    private IEnumerable<(string Source, LogLine Line)> Ask(string[] question) =>
        commands.Run("journalctl", ["--no-pager", "-q", "-o", "json", "--output-fields=MESSAGE,PRIORITY,SYSLOG_IDENTIFIER", .. question])
            .Output.Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(Parse);

    private static (string Source, LogLine Line) Parse(string json)
    {
        var entry = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(json)!;
        return (Text(entry, "SYSLOG_IDENTIFIER", "unknown"), new LogLine(
            long.Parse(Text(entry, "__REALTIME_TIMESTAMP", "0"), CultureInfo.InvariantCulture) / 1_000_000,
            int.Parse(Text(entry, "PRIORITY", "6"), CultureInfo.InvariantCulture),
            Tidy(Text(entry, "MESSAGE", "(nothing readable)"))));
    }

    private static string Text(Dictionary<string, JsonElement> entry, string name, string missing) =>
        entry.GetValueOrDefault(name) switch
        {
            { ValueKind: JsonValueKind.String } text => text.GetString()!,
            // The journal gives text it can't be sure of, such as coloured output, as a list of bytes.
            { ValueKind: JsonValueKind.Array } bytes => Encoding.UTF8.GetString([.. bytes.EnumerateArray().Select(b => b.GetByte())]),
            _ => missing,
        };

    private static string Tidy(string message)
    {
        var plain = Colours.Replace(message, "");
        return plain.Length > LongestLine ? plain[..LongestLine] + "…" : plain;
    }

    /// <summary>The past day's errors, then the past hour's warnings, each gathered by program with the latest first.</summary>
    public IReadOnlyList<Problem> ReadProblems() =>
        [.. Problems(isError: true, "0..3", "-24h"), .. Problems(isError: false, "4..4", "-1h")];

    private IEnumerable<Problem> Problems(bool isError, string priorities, string since) =>
        Ask(["-n", MostProblems, "-p", priorities, "--since", since])
            .GroupBy(e => e.Source, e => e.Line)
            .Select(g => new Problem(g.Key, isError, g.Count(), g.Last().At, g.Last().Message))
            .OrderByDescending(p => p.LastAt);
}
