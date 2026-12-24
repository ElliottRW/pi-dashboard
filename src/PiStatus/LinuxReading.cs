namespace PiStatus;

/// <summary>How hard the Pi is working. Anything that couldn't be read is null.</summary>
/// <param name="UptimeSeconds">Seconds since it started.</param>
/// <param name="LoadPercent">Average load over five minutes, as a share of all the cores. Over 100 means work is queueing.</param>
/// <param name="MemoryPercent">Share of memory in use.</param>
/// <param name="FanRpm">Fan speed; 0 means it is resting.</param>
/// <param name="DiskPercent">Share of the memory card in use.</param>
/// <param name="DiskFreeGb">Space left on the memory card.</param>
public sealed record LinuxReading(long? UptimeSeconds, double? LoadPercent, double? MemoryPercent, int? FanRpm, double DiskPercent, double DiskFreeGb);
