using System.Text.Json;

namespace PiStatus;

/// <summary>Turns what is wrong into messages, without repeating itself.</summary>
/// <param name="phone">Sends the messages.</param>
/// <param name="path">The file that remembers what was seen and said last time.</param>
public sealed class Alerts(INotifier phone, string path)
{
    private static readonly TimeSpan QuietDelay = TimeSpan.FromMinutes(60);
    // ntfy.sh allows 250 messages a day from one home, so this can't happen on every run.
    private static readonly TimeSpan PutOffEvery = TimeSpan.FromMinutes(30);

    /// <summary>Sends whatever has changed since the last run.</summary>
    /// <param name="concerns">Everything wrong at the moment.</param>
    /// <param name="now">The time, in seconds since 1970.</param>
    public void Update(IReadOnlyList<Concern> concerns, long now)
    {
        var last = Recall();
        var quietSetAt = PutOffQuietMessage(last.QuietSetAt, now);
        // Seen twice running, so a blip or a service that restarts itself doesn't bother anyone.
        var started = concerns.Where(c => last.Seen.Contains(c.Key) && last.Reported.All(r => r.Key != c.Key)).ToList();
        if (started.Count > 0) phone.Send("homepi needs attention", Lines(started), isUrgent: true);
        var over = last.Reported.Where(r => concerns.All(c => c.Key != r.Key)).ToList();
        if (over.Count > 0) phone.Send("homepi is fixed", $"No longer a problem: {Lines(over)}", isUrgent: false);
        // Saved only once everything is sent, so a message that failed is tried again next time.
        File.WriteAllText(path, JsonSerializer.Serialize(new Memory([.. concerns.Select(c => c.Key)], [.. last.Reported.Except(over), .. started], quietSetAt)));
    }

    // A Pi with no power can't say so. Instead it leaves a message with ntfy to be sent in an hour, and keeps putting it
    // off while it's running. The titles match the check GitHub runs, so whichever speaks first, the other stays silent.
    private long PutOffQuietMessage(long setAt, long now)
    {
        if (setAt > 0 && now - setAt >= QuietDelay.TotalSeconds) phone.Send("homepi is back", "It was quiet for a while, and is sending updates again.", isUrgent: false);
        if (now - setAt < PutOffEvery.TotalSeconds) return setAt;
        phone.SendLater("homepi has gone quiet", "No word from it for at least half an hour. The Pi, its power or your home internet may be down.", QuietDelay);
        return now;
    }

    private Memory Recall()
    {
        try
        {
            return File.Exists(path) ? JsonSerializer.Deserialize<Memory>(File.ReadAllText(path))! : Memory.Blank;
        }
        catch (JsonException)
        {
            // A power cut can leave half a file; repeating an alert is better than never sending another.
            return Memory.Blank;
        }
    }

    private static string Lines(IEnumerable<Concern> concerns) => string.Join('\n', concerns.Select(c => c.Message));

    private sealed record Memory(List<string> Seen, List<Concern> Reported, long QuietSetAt)
    {
        public static Memory Blank => new([], [], 0);
    }
}
