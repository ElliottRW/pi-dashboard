namespace PiStatus;

/// <summary>Something that needs a person to look at it.</summary>
/// <param name="Key">Names the problem and stays the same for as long as it lasts, even as the numbers in the message change.</param>
/// <param name="Message">What is wrong, in plain words.</param>
public sealed record Concern(string Key, string Message);
