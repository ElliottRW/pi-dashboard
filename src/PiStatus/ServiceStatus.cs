namespace PiStatus;

/// <summary>How one service is doing.</summary>
/// <param name="Name">Its name, without <c>.service</c>.</param>
/// <param name="Description">What it says it is for.</param>
/// <param name="IsUser">Whether it belongs to the user rather than the whole system.</param>
/// <param name="State"><c>running</c>, <c>failed</c>, <c>waiting</c> (for its timer) or <c>stopped</c>.</param>
/// <param name="Since">When it started running, in seconds since 1970.</param>
/// <param name="LastRun">When it last finished, in seconds since 1970.</param>
/// <param name="NextRun">When its timer starts it next, in seconds since 1970.</param>
/// <param name="Restarts">How often systemd has had to restart it.</param>
public sealed record ServiceStatus(string Name, string Description, bool IsUser, string State, long? Since, long? LastRun, long? NextRun, int Restarts);
