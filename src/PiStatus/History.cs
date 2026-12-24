using System.Text.Json;

namespace PiStatus;

/// <summary>The past week's readings, kept in one small file.</summary>
/// <param name="path">Where the file is. It and its folder are made when first needed.</param>
public sealed class History(string path)
{
    private const long SecondsKept = 7 * 24 * 60 * 60;

    /// <summary>Every reading kept so far, oldest first.</summary>
    public IReadOnlyList<Sample> Read()
    {
        if (!File.Exists(path)) return [];
        try
        {
            return JsonSerializer.Deserialize<List<Sample>>(File.ReadAllText(path)) ?? [];
        }
        catch (JsonException)
        {
            // A power cut can leave half a file; carrying on matters more than old charts.
            return [];
        }
    }

    /// <summary>Adds a reading, drops those over a week old and saves the file.</summary>
    /// <returns>Every reading, including the new one.</returns>
    public IReadOnlyList<Sample> Add(Sample sample)
    {
        List<Sample> samples = [.. Read().Where(s => s.At >= sample.At - SecondsKept), sample];
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, JsonSerializer.Serialize(samples));
        return samples;
    }
}
