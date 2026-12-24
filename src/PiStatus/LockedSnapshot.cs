namespace PiStatus;

/// <summary>A locked snapshot, safe to publish. The names match the running dashboard's locked files.</summary>
/// <param name="Salt">Mixed into the password to make the key. Not secret.</param>
/// <param name="Iter">How many rounds turn the password into the key.</param>
/// <param name="Iv">The number used once for this snapshot. Not secret.</param>
/// <param name="Ct">The locked contents, followed by the seal that proves they weren't changed.</param>
public sealed record LockedSnapshot(string Salt, int Iter, string Iv, string Ct);
