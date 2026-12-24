namespace PiStatus;

/// <summary>What a command left behind when it finished.</summary>
/// <param name="ExitCode">Zero when the command worked.</param>
/// <param name="Output">Everything it wrote to standard output.</param>
/// <param name="Error">Everything it wrote to standard error.</param>
public sealed record CommandResult(int ExitCode, string Output, string Error)
{
    /// <summary>Whether the command reported success.</summary>
    public bool Succeeded => ExitCode == 0;
}

/// <summary>Runs other programs, so tests can stand in for the Pi's own tools.</summary>
public interface ICommandRunner
{
    /// <summary>Runs a program and waits for it. A program that can't start is a failed result, not an exception.</summary>
    /// <param name="program">The program's name or path.</param>
    /// <param name="arguments">Its arguments, passed as they are with no shell in between.</param>
    CommandResult Run(string program, params string[] arguments);
}
