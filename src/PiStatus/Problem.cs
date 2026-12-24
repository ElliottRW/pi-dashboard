namespace PiStatus;

/// <summary>Errors or warnings from one program, gathered into one row.</summary>
/// <param name="Source">The program.</param>
/// <param name="IsError">True for errors, false for warnings.</param>
/// <param name="Count">How many there were.</param>
/// <param name="LastAt">When the latest was, in seconds since 1970.</param>
/// <param name="Message">What the latest one said.</param>
public sealed record Problem(string Source, bool IsError, int Count, long LastAt, string Message);
