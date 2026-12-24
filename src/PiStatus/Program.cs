namespace PiStatus;

/// <summary>Where the app starts.</summary>
public static class Program
{
    /// <summary>Runs the app on the real Pi.</summary>
    /// <param name="args">See <c>README.md</c>.</param>
    /// <returns>The exit code: 0 when it worked.</returns>
    public static int Main(string[] args) => new StatusApp(new ProcessRunner(), "/", TimeProvider.System, Console.Out, Console.Error, NtfyNotifier.Connect).Run(args);
}
