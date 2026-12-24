namespace PiStatus;

/// <summary>One line of a log.</summary>
/// <param name="At">When it was written, in seconds since 1970.</param>
/// <param name="Priority">How serious it is, from 0 (emergency) through 3 (error) and 4 (warning) to 7 (debug).</param>
/// <param name="Message">What it says.</param>
public sealed record LogLine(long At, int Priority, string Message);
