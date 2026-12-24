using System.Net;
using System.Text.Json;

namespace PiStatus.Tests;

/// <summary>Sending messages through ntfy, checked against a pretend server.</summary>
public sealed class NtfyNotifierTests
{
    private readonly PretendNtfy server = new();

    private NtfyNotifier Notifier => new(new HttpClient(server), NtfyNotifier.ServerFor(null), "secret-topic");

    /// <summary>The topic goes in the body, never in the address, so it can't end up in an error message.</summary>
    [Fact]
    public void Sends_a_message()
    {
        Notifier.Send("homepi needs attention", "booker has failed", isUrgent: true);

        Assert.Equal("POST https://ntfy.sh/", server.Request);
        Assert.Equal(("secret-topic", "homepi needs attention", "booker has failed", 4), (server.Text("topic"), server.Text("title"), server.Text("message"), server.Body.GetProperty("priority").GetInt32()));
        Assert.False(server.Body.TryGetProperty("delay", out _));
    }

    /// <summary>Good news doesn't need to interrupt anyone.</summary>
    [Fact]
    public void Good_news_has_ordinary_priority()
    {
        Notifier.Send("homepi is back", "", isUrgent: false);

        Assert.Equal(3, server.Body.GetProperty("priority").GetInt32());
    }

    /// <summary>Using the same sequence each time makes ntfy replace the waiting message instead of adding another.</summary>
    [Fact]
    public void Schedules_a_message_that_the_next_one_replaces()
    {
        Notifier.SendLater("homepi has gone quiet", "Oh dear", TimeSpan.FromHours(1));

        Assert.Equal(("60m", "homepi-quiet", "homepi has gone quiet"), (server.Text("delay"), server.Text("sequence_id"), server.Text("title")));
    }

    /// <summary>A refused message is an error, so it is tried again next time.</summary>
    [Fact]
    public void Says_so_when_ntfy_refuses()
    {
        server.Status = HttpStatusCode.TooManyRequests;

        var error = Assert.Throws<HttpRequestException>(() => Notifier.Send("a", "b", isUrgent: false));

        Assert.Contains("429", error.Message);
        Assert.DoesNotContain("secret-topic", error.ToString());
    }

    /// <summary>It uses ntfy.sh unless a trial run names another server.</summary>
    [Theory]
    [InlineData(null, "https://ntfy.sh/")]
    [InlineData("http://127.0.0.1:4318", "http://127.0.0.1:4318/")]
    public void Chooses_the_server(string? named, string expected) => Assert.Equal(expected, NtfyNotifier.ServerFor(named).ToString());

    /// <summary>The real connection is ready to use.</summary>
    [Fact]
    public void Connects() => Assert.IsType<NtfyNotifier>(NtfyNotifier.Connect("secret-topic"));

    private sealed class PretendNtfy : HttpMessageHandler
    {
        public HttpStatusCode Status { get; set; } = HttpStatusCode.OK;

        public string Request { get; private set; } = "";

        public JsonElement Body { get; private set; }

        public string? Text(string name) => Body.GetProperty(name).GetString();

        protected override HttpResponseMessage Send(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Request = $"{request.Method} {request.RequestUri}";
            Body = JsonDocument.Parse(request.Content!.ReadAsStream(cancellationToken)).RootElement;
            return new HttpResponseMessage(Status);
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) => throw new NotSupportedException();
    }
}
