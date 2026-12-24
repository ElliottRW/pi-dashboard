using System.ComponentModel;
using System.Diagnostics;

namespace PiStatus;

/// <summary>Runs real programs.</summary>
/// <param name="limit">How long a program may take before it is stopped. A minute if not given.</param>
public sealed class ProcessRunner(TimeSpan? limit = null) : ICommandRunner
{
    // The codes a shell uses for the same two problems.
    private const int NotFound = 127;
    private const int TimedOut = 124;
    private readonly TimeSpan limit = limit ?? TimeSpan.FromMinutes(1);

    /// <inheritdoc />
    public CommandResult Run(string program, params string[] arguments)
    {
        try
        {
            using var process = Process.Start(new ProcessStartInfo(program, arguments) { RedirectStandardOutput = true, RedirectStandardError = true })!;
            // Both are read at once: a program stops and waits if either fills up.
            var output = process.StandardOutput.ReadToEndAsync();
            var error = process.StandardError.ReadToEndAsync();
            if (!process.WaitForExit(limit))
            {
                process.Kill(entireProcessTree: true);
                return new CommandResult(TimedOut, "", $"{program} took too long and was stopped");
            }
            return new CommandResult(process.ExitCode, output.Result, error.Result);
        }
        catch (Win32Exception problem)
        {
            return new CommandResult(NotFound, "", $"{program}: {problem.Message}");
        }
    }
}
