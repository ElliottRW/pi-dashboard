namespace PiStatus;

/// <summary>Sends messages to a phone.</summary>
public interface INotifier
{
    /// <summary>Sends a message now.</summary>
    /// <param name="title">The headline.</param>
    /// <param name="message">The details.</param>
    /// <param name="isUrgent">Whether it should stand out from ordinary messages.</param>
    void Send(string title, string message, bool isUrgent);

    /// <summary>Leaves an urgent message to be delivered later, in place of the last one left. Sending it again puts it off.</summary>
    /// <param name="title">The headline.</param>
    /// <param name="message">The details.</param>
    /// <param name="delay">How long to wait.</param>
    void SendLater(string title, string message, TimeSpan delay);
}
