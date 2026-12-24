namespace PiStatus;

/// <summary>How much power the Pi is using.</summary>
/// <param name="Watts">Watts used by the board's own supply rails.</param>
/// <param name="SupplyVolts">Volts arriving from the power supply; it should be close to 5.</param>
public sealed record PowerReading(double? Watts, double? SupplyVolts);
