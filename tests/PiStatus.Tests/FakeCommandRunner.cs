namespace PiStatus.Tests;

/// <summary>Answers commands from a list of canned replies and records what was asked.</summary>
public sealed class FakeCommandRunner : ICommandRunner
{
    private readonly List<(string Contains, CommandResult Result)> replies = [];

    /// <summary>Every command line run so far.</summary>
    public List<string> Commands { get; } = [];

    /// <summary>Replies to any command line that contains the given text. Earlier replies win.</summary>
    public FakeCommandRunner On(string contains, string output, int exitCode = 0, string error = "")
    {
        replies.Add((contains, new CommandResult(exitCode, output, error)));
        return this;
    }

    /// <inheritdoc />
    public CommandResult Run(string program, params string[] arguments)
    {
        var line = string.Join(' ', [program, .. arguments]);
        Commands.Add(line);
        return replies.Where(r => line.Contains(r.Contains)).Select(r => r.Result)
            .FirstOrDefault(new CommandResult(127, "", "not found"));
    }
}
