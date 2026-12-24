namespace PiStatus;

/// <summary>One point on the charts.</summary>
/// <param name="At">When it was taken, in seconds since 1970.</param>
/// <param name="Temperature">Processor temperature in °C.</param>
/// <param name="Watts">Power used by the board.</param>
/// <param name="LoadPercent">Load as a share of all the cores.</param>
/// <param name="MemoryPercent">Share of memory in use.</param>
public sealed record Sample(long At, double? Temperature, double? Watts, double? LoadPercent, double? MemoryPercent);
