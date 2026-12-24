using System.Text;
using System.Text.Json;

namespace PiStatus;

/// <summary>Sends messages through ntfy.sh.</summary>
/// <param name="http">Makes the requests.</param>
/// <param name="server">The ntfy server.</param>
/// <param name="topic">Where the messages go. Anyone who knows it can read them, so it is kept out of every error.</param>
public sealed class NtfyNotifier(HttpClient http, Uri server, string topic) : INotifier
{
    private const int Ordinary = 3;
    private const int High = 4;

    /// <summary>Connects to ntfy.sh, or to the server named in <c>NTFY_SERVER</c> for a trial run.</summary>
    /// <param name="topic">Where the messages go.</param>
    public static INotifier Connect(string topic) => new NtfyNotifier(new HttpClient { Timeout = TimeSpan.FromSeconds(20) }, ServerFor(Environment.GetEnvironmentVariable("NTFY_SERVER")), topic);

    /// <summary>The server to use: ntfy.sh unless another is named.</summary>
    public static Uri ServerFor(string? named) => new(named ?? "https://ntfy.sh/");

    /// <inheritdoc />
    public void Send(string title, string message, bool isUrgent) =>
        Post(new { topic, title, message, priority = isUrgent ? High : Ordinary });

    /// <inheritdoc />
    public void SendLater(string title, string message, TimeSpan delay) =>
        Post(new { topic, title, message, priority = High, delay = $"{delay.TotalMinutes:0}m", sequence_id = "homepi-quiet" });

    private void Post(object body)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, server) { Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json") };
        using var reply = http.Send(request);
        reply.EnsureSuccessStatusCode();
    }
}
