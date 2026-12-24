namespace PiStatus.Tests;

/// <summary>Deciding what needs a person's attention.</summary>
public sealed class ConcernsTests
{
    private static readonly LinuxReading Healthy = new(100, 1, 12, 1800, 12, 52);
    private static readonly Throttling Fine = new([], ["Low voltage"]);

    /// <summary>A healthy Pi, even one that had trouble earlier, raises nothing.</summary>
    [Fact]
    public void Nothing_is_raised_when_all_is_well() =>
        Assert.Empty(Concerns.Find(79.9, Fine, Healthy with { MemoryPercent = 89.9, DiskPercent = 89.9 }, [Service("a", "running"), Service("b", "waiting"), Service("c", "stopped")]));

    /// <summary>Readings that couldn't be taken aren't a reason to worry someone.</summary>
    [Fact]
    public void Missing_readings_raise_nothing() =>
        Assert.Empty(Concerns.Find(null, Fine, Healthy with { MemoryPercent = null }, []));

    /// <summary>Failed services come first, then what the Pi itself is suffering from.</summary>
    [Fact]
    public void Everything_wrong_is_listed_in_plain_words() =>
        Assert.Equal(
            ["booker has failed", "Low voltage", "Running hot at 81 °C", "Memory is 93% full", "Storage is 95% full"],
            Concerns.Find(81.2, new Throttling(["Low voltage"], []), Healthy with { MemoryPercent = 93, DiskPercent = 95 }, [Service("fine", "running"), Service("booker", "failed")]).Select(c => c.Message));

    /// <summary>The key stays the same while the numbers move, so 81 °C then 82 °C is one problem and not two.</summary>
    [Fact]
    public void A_concern_keeps_its_key_as_its_numbers_change()
    {
        var first = Assert.Single(Concerns.Find(80, Fine, Healthy, []));
        var second = Assert.Single(Concerns.Find(82, Fine, Healthy, []));

        Assert.Equal(first.Key, second.Key);
        Assert.NotEqual(first.Message, second.Message);
    }

    private static ServiceStatus Service(string name, string state) => new(name, "", true, state, null, null, null, 0);
}
