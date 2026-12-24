using System.Globalization;
using System.Text.RegularExpressions;

namespace PiStatus;

/// <summary>Reads the sensors only the Pi's firmware knows about, through <c>vcgencmd</c>.</summary>
/// <param name="commands">Runs <c>vcgencmd</c>.</param>
public sealed class PiFirmware(ICommandRunner commands)
{
    private static readonly Regex Temperature = new(@"temp=([\d.]+)");
    private static readonly Regex Rail = new(@"(?<name>\w+)_[AV] \w+\(\d+\)=(?<value>[\d.]+)");
    private static readonly Regex ThrottlingFlags = new(@"throttled=0x([0-9a-f]+)");

    /// <summary>The processor's temperature in °C, or null if it can't be read.</summary>
    public double? ReadTemperature() => Number(Temperature.Match(Ask("measure_temp")));

    private string Ask(string question) => commands.Run("vcgencmd", question).Output;

    private static double? Number(Match match) =>
        match.Success ? double.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture) : null;

    /// <summary>
    /// The power the board's supply rails are using. It leaves out USB devices and the losses in the power
    /// supply, because the Pi can't measure those, so the plug always draws more than this.
    /// </summary>
    public PowerReading ReadPower()
    {
        var rails = Rail.Matches(Ask("pmic_read_adc"))
            .ToLookup(m => m.Groups["name"].Value, m => double.Parse(m.Groups["value"].Value, CultureInfo.InvariantCulture));
        if (rails.Count == 0) return new PowerReading(null, null);
        // Each rail reports amps and volts on separate lines; a name seen once has nothing to multiply by.
        var watts = rails.Where(r => r.Count() == 2).Sum(r => r.First() * r.Last());
        return new PowerReading(Math.Round(watts, 2), Math.Round(rails["EXT5V"].Single(), 2));
    }

    private static readonly string[] ThrottlingReasons = ["Low voltage", "Speed capped", "Slowed down", "Running hot"];

    /// <summary>Whether low voltage or heat is holding the Pi back, now or earlier.</summary>
    public Throttling ReadThrottling()
    {
        var match = ThrottlingFlags.Match(Ask("get_throttled"));
        var flags = match.Success ? Convert.ToInt32(match.Groups[1].Value, 16) : 0;
        return new Throttling(Reasons(flags), Reasons(flags >> 16));
    }

    private static string[] Reasons(int flags) => [.. ThrottlingReasons.Where((_, bit) => (flags >> bit & 1) == 1)];
}
