namespace PiStatus.Tests;

/// <summary>Reading the files where Linux reports on itself, from a pretend Pi made of a few files.</summary>
public sealed class LinuxSystemTests : IDisposable
{
    private readonly DirectoryInfo root = Directory.CreateTempSubdirectory("pi-status-");

    /// <inheritdoc />
    public void Dispose() => root.Delete(recursive: true);

    /// <summary>Uptime is the first number in the file.</summary>
    [Fact]
    public void Reads_the_uptime()
    {
        Write("proc/uptime", "10462.60 41325.77\n");

        Assert.Equal(10462, Read().UptimeSeconds);
    }

    private LinuxReading Read() => new LinuxSystem(root.FullName).Read();

    private void Write(string path, string text)
    {
        var file = new FileInfo(Path.Combine(root.FullName, path));
        file.Directory!.Create();
        File.WriteAllText(file.FullName, text);
    }

    /// <summary>A load of 2 on 4 cores is half of what the Pi can do. It uses the 5-minute average.</summary>
    [Fact]
    public void Turns_the_load_into_a_share_of_all_cores()
    {
        Write("proc/loadavg", "0.10 2.00 0.30 1/247 9676\n");
        Write("proc/cpuinfo", "processor\t: 0\nprocessor\t: 1\nprocessor\t: 2\nprocessor\t: 3\nRevision\t: x\n");

        Assert.Equal(50, Read().LoadPercent);
    }

    /// <summary>Memory Linux can hand back at once counts as free, so only the rest is in use.</summary>
    [Fact]
    public void Reads_the_memory_in_use()
    {
        Write("proc/meminfo", "MemTotal:        4000000 kB\nMemFree:          100000 kB\nMemAvailable:    3000000 kB\n");

        Assert.Equal(25, Read().MemoryPercent);
    }

    /// <summary>The fan's folder number changes between restarts, so it is found by its file name.</summary>
    [Fact]
    public void Finds_the_fan_speed()
    {
        Write("sys/class/hwmon/hwmon0/temp1_input", "45750\n");
        Write("sys/class/hwmon/hwmon2/fan1_input", "1821\n");

        Assert.Equal(1821, Read().FanRpm);
    }

    /// <summary>Linux holds some space back for itself. Leaving it out of the sum gives the same figure as <c>df</c>.</summary>
    [Fact]
    public void Reads_the_disk_the_way_df_does()
    {
        Assert.Equal((12.5, 70), LinuxSystem.DiskUse(totalBytes: 90_000_000_000, freeBytes: 80_000_000_000, availableBytes: 70_000_000_000));
        Assert.InRange(Read().DiskPercent, 0.1, 100);
        Assert.InRange(Read().DiskFreeGb, 0.1, 1_000_000);
    }

    /// <summary>Missing files leave gaps instead of stopping the whole reading.</summary>
    [Fact]
    public void Leaves_gaps_for_anything_missing()
    {
        var reading = Read();

        Assert.Equal((null, null, null, null), (reading.UptimeSeconds, reading.LoadPercent, reading.MemoryPercent, reading.FanRpm));
    }
}
