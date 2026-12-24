namespace PiStatus;

/// <summary>Reasons the Pi has held itself back, in plain words.</summary>
/// <param name="Now">What is happening at the moment.</param>
/// <param name="SinceStart">What has happened at any point since the Pi started.</param>
public sealed record Throttling(IReadOnlyList<string> Now, IReadOnlyList<string> SinceStart);
