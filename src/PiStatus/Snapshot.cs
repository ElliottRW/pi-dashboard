namespace PiStatus;

/// <summary>Everything the page shows.</summary>
/// <param name="GeneratedAt">When it was taken, in seconds since 1970.</param>
/// <param name="Temperature">Processor temperature in °C.</param>
/// <param name="Power">Power used by the board.</param>
/// <param name="Throttling">Whether low voltage or heat is holding the Pi back.</param>
/// <param name="System">How hard the Pi is working.</param>
/// <param name="Concerns">What needs attention, most important first.</param>
/// <param name="Services">Every service set up on it, with its log.</param>
/// <param name="Problems">Recent errors and warnings from any program.</param>
/// <param name="History">The past week's readings, including this one.</param>
public sealed record Snapshot(
    long GeneratedAt,
    double? Temperature,
    PowerReading Power,
    Throttling Throttling,
    LinuxReading System,
    IReadOnlyList<Concern> Concerns,
    IReadOnlyList<ServiceReport> Services,
    IReadOnlyList<Problem> Problems,
    IReadOnlyList<Sample> History)
{
    /// <summary>This snapshot as a point on the charts.</summary>
    public static Sample ToSample(long at, double? temperature, PowerReading power, LinuxReading system) =>
        new(at, temperature, power.Watts, system.LoadPercent, system.MemoryPercent);
}

/// <summary>A service together with its latest log lines.</summary>
/// <param name="Service">How it is doing.</param>
/// <param name="Logs">Its log, oldest first.</param>
public sealed record ServiceReport(ServiceStatus Service, IReadOnlyList<LogLine> Logs);
