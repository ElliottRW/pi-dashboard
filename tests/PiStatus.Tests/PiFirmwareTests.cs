namespace PiStatus.Tests;

/// <summary>Reading the Pi's own sensors through <c>vcgencmd</c>.</summary>
public sealed class PiFirmwareTests
{
    /// <summary>The temperature is the number inside the firmware's reply.</summary>
    [Fact]
    public void Reads_the_temperature() =>
        Assert.Equal(47.2, With("measure_temp", "temp=47.2'C\n").ReadTemperature());

    private static PiFirmware With(string command, string reply) => new(new FakeCommandRunner().On(command, reply));

    private const string Rails = """
         3V3_SYS_A current(1)=0.50000000A
         VDD_CORE_A current(7)=2.00000000A
         HDMI_A current(22)=0.00000000A
         3V3_SYS_V volt(9)=3.30000000V
         VDD_CORE_V volt(15)=0.80000000V
         HDMI_V volt(23)=5.11344000V
         EXT5V_V volt(24)=5.11746000V
         BATT_V volt(25)=0.00000000V
        """;

    /// <summary>Power is volts times amps, added up over the rails that report both.</summary>
    [Fact]
    public void Adds_up_the_power_of_every_rail() =>
        Assert.Equal(3.25, With("pmic_read_adc", Rails).ReadPower().Watts);

    /// <summary>The voltage arriving from the plug shows whether the power supply is coping.</summary>
    [Fact]
    public void Reads_the_supply_voltage() =>
        Assert.Equal(5.12, With("pmic_read_adc", Rails).ReadPower().SupplyVolts);

    /// <summary>A failed reading is missing, not zero, so the page can't show a false "0 W".</summary>
    [Fact]
    public void Reports_nothing_when_the_firmware_does_not_answer()
    {
        var firmware = new PiFirmware(new FakeCommandRunner());

        Assert.Null(firmware.ReadTemperature());
        Assert.Equal(new PowerReading(null, null), firmware.ReadPower());
    }

    /// <summary>The low bits say what is wrong now, and bits 16 to 19 what has happened since the Pi started.</summary>
    [Theory]
    [InlineData("throttled=0x0", "", "")]
    [InlineData("throttled=0x1", "Low voltage", "")]
    [InlineData("throttled=0x50005", "Low voltage, Slowed down", "Low voltage, Slowed down")]
    [InlineData("throttled=0xa0000", "", "Speed capped, Running hot")]
    [InlineData("", "", "")]
    public void Explains_the_throttling_flags(string reply, string now, string sinceStart)
    {
        var throttling = With("get_throttled", reply).ReadThrottling();

        Assert.Equal(now, string.Join(", ", throttling.Now));
        Assert.Equal(sinceStart, string.Join(", ", throttling.SinceStart));
    }
}
