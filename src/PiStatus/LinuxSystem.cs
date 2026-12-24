using System.Globalization;

namespace PiStatus;

/// <summary>Reads the files where Linux reports on itself.</summary>
/// <param name="root">The top of the file system: <c>/</c> on the Pi, a folder in tests.</param>
public sealed class LinuxSystem(string root)
{
    /// <summary>Takes one reading of everything.</summary>
    public LinuxReading Read()
    {
        var drive = new DriveInfo(root);
        var disk = DiskUse(drive.TotalSize, drive.TotalFreeSpace, drive.AvailableFreeSpace);
        return new LinuxReading(
            (long?)FirstNumber("proc/uptime"),
            LoadPercent(),
            MemoryPercent(),
            FanRpm(),
            disk.Percent,
            disk.FreeGb);
    }

    /// <summary>Works out disk use the way <c>df</c> does, leaving out the space Linux keeps for itself.</summary>
    /// <param name="totalBytes">The size of the drive.</param>
    /// <param name="freeBytes">Everything unused, including the space kept back.</param>
    /// <param name="availableBytes">What can actually be used.</param>
    public static (double Percent, double FreeGb) DiskUse(long totalBytes, long freeBytes, long availableBytes)
    {
        var used = totalBytes - freeBytes;
        return (Math.Round(100.0 * used / (used + availableBytes), 1), Math.Round(availableBytes / 1e9, 1));
    }

    private int? FanRpm()
    {
        var sensors = new DirectoryInfo(Path.Combine(root, "sys/class/hwmon"));
        // Each sensor is a link to a folder, which a recursive search would not follow.
        var fan = sensors.Exists ? sensors.GetDirectories().FirstOrDefault(d => File.Exists(Path.Combine(d.FullName, "fan1_input"))) : null;
        return fan is null ? null : (int?)FirstNumber(Path.Combine("sys/class/hwmon", fan.Name, "fan1_input"));
    }

    private double? FirstNumber(string path) => Text(path) is { } text ? Number(text.Split()[0]) : null;

    private string? Text(string path)
    {
        var file = Path.Combine(root, path);
        return File.Exists(file) ? File.ReadAllText(file) : null;
    }

    private static double Number(string text) => double.Parse(text, CultureInfo.InvariantCulture);

    private double? LoadPercent()
    {
        if (Text("proc/loadavg") is not { } load || Text("proc/cpuinfo") is not { } cpu) return null;
        var cores = cpu.Split('\n').Count(line => line.StartsWith("processor", StringComparison.Ordinal));
        return Math.Round(Number(load.Split()[1]) / cores * 100, 1);
    }

    private double? MemoryPercent()
    {
        if (Text("proc/meminfo") is not { } memory) return null;
        var sizes = memory.Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line.Split((char[])[':', ' '], StringSplitOptions.RemoveEmptyEntries))
            .ToDictionary(parts => parts[0], parts => Number(parts[1]));
        return Math.Round(100 - sizes["MemAvailable"] / sizes["MemTotal"] * 100, 1);
    }
}
