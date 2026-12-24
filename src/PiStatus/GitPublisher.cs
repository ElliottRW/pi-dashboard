namespace PiStatus;

/// <summary>Publishes the snapshot as the only commit on a branch of its own.</summary>
/// <param name="commands">Runs <c>git</c>.</param>
/// <param name="folder">Where to keep the local copy. It is made when first needed.</param>
/// <param name="keyFile">The SSH key that may write to the repository.</param>
/// <param name="remote">The repository's address.</param>
public sealed class GitPublisher(ICommandRunner commands, string folder, string keyFile, string remote)
{
    /// <summary>The branch that holds the snapshot, away from the website's own files.</summary>
    public const string Branch = "data";

    /// <summary>The snapshot's file name on that branch.</summary>
    public const string FileName = "status.json";

    /// <summary>Replaces whatever was published before.</summary>
    /// <exception cref="InvalidOperationException">Git could not do it; the message says why.</exception>
    public void Publish(string contents)
    {
        if (!Directory.Exists(Path.Combine(folder, ".git"))) SetUp();
        File.WriteAllText(Path.Combine(folder, FileName), contents);
        Git("add", FileName);
        var isFirst = !commands.Run("git", "-C", folder, "rev-parse", "-q", "--verify", "HEAD").Succeeded;
        Git(["commit", "-q", "--allow-empty", "-m", "Latest snapshot", .. isFirst ? Array.Empty<string>() : ["--amend", "--reset-author"]]);
        Git("push", "-q", "--force", "origin", Branch);
        // Each replaced snapshot would otherwise stay on the memory card.
        Git("prune", "--expire=now");
    }

    private void SetUp()
    {
        Directory.CreateDirectory(folder);
        Git("init", "-q", "-b", Branch);
        Git("remote", "add", "origin", remote);
        Git("config", "user.name", "pi-status");
        Git("config", "user.email", "pi-status@homepi.invalid");
        Git("config", "core.logAllRefUpdates", "false");
        // Inside the service, SSH refuses the system's own config files, hence -F none.
        Git("config", "core.sshCommand", $"ssh -F none -i '{keyFile}' -o IdentitiesOnly=yes -o BatchMode=yes");
    }

    private void Git(params string[] arguments)
    {
        var result = commands.Run("git", ["-C", folder, .. arguments]);
        if (!result.Succeeded) throw new InvalidOperationException($"git {arguments[0]} failed: {result.Error.Trim()}");
    }
}
