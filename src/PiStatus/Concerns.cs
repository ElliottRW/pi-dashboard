namespace PiStatus;

/// <summary>Decides what needs attention. The web page and the phone alerts both use this, so they always agree.</summary>
public static class Concerns
{
    // The Pi 5 starts slowing itself down at about this temperature.
    private const double HotCelsius = 80;
    private const double NearlyFullPercent = 90;

    /// <summary>Everything wrong at the moment, most important first.</summary>
    public static IReadOnlyList<Concern> Find(double? temperature, Throttling throttling, LinuxReading system, IEnumerable<ServiceStatus> services) =>
    [
        .. services.Where(s => s.State == "failed").Select(s => new Concern($"service {s.Name}", $"{s.Name} has failed")),
        .. throttling.Now.Select(reason => new Concern(reason, reason)),
        .. When(temperature >= HotCelsius, "temperature", $"Running hot at {temperature:0} °C"),
        .. When(system.MemoryPercent >= NearlyFullPercent, "memory", $"Memory is {system.MemoryPercent:0}% full"),
        .. When(system.DiskPercent >= NearlyFullPercent, "storage", $"Storage is {system.DiskPercent:0}% full"),
    ];

    private static Concern[] When(bool isWrong, string key, string message) => isWrong ? [new Concern(key, message)] : [];
}
