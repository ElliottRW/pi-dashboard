using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;

namespace PiStatus;

/// <summary>Locks snapshots with a password (AES-256-GCM), in a form a web browser can open by itself.</summary>
public sealed class SnapshotLock
{
    private const int Iterations = 600_000;
    private const int SealBytes = 16;
    private const int ShortestPassword = 16;
    private readonly byte[] salt;
    private readonly byte[] key;

    private SnapshotLock(string password, byte[] salt)
    {
        this.salt = salt;
        key = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, 32);
    }

    /// <summary>Makes a lock from the password in a file.</summary>
    /// <param name="passwordFile">Holds the password on one line.</param>
    /// <param name="saltFile">Holds the salt, made the first time. Keeping it lets a browser remember its key.</param>
    /// <exception cref="InvalidOperationException">The password is too short to protect a public file.</exception>
    public static SnapshotLock Open(string passwordFile, string saltFile)
    {
        var password = File.ReadAllText(passwordFile).Trim();
        if (password.Length < ShortestPassword)
            throw new InvalidOperationException($"The password needs at least {ShortestPassword} characters, because anyone can download the locked file and try to guess it.");
        if (!File.Exists(saltFile))
        {
            Directory.CreateDirectory(Path.GetDirectoryName(saltFile)!);
            File.WriteAllBytes(saltFile, RandomNumberGenerator.GetBytes(16));
        }
        return new SnapshotLock(password, File.ReadAllBytes(saltFile));
    }

    /// <summary>Squashes and locks some text.</summary>
    public LockedSnapshot Lock(string text)
    {
        var plain = Compress(text);
        var iv = RandomNumberGenerator.GetBytes(12);
        var locked = new byte[plain.Length + SealBytes];
        using var aes = new AesGcm(key, SealBytes);
        aes.Encrypt(iv, plain, locked.AsSpan(0, plain.Length), locked.AsSpan(plain.Length));
        return new LockedSnapshot(Convert.ToBase64String(salt), Iterations, Convert.ToBase64String(iv), Convert.ToBase64String(locked));
    }

    private static byte[] Compress(string text)
    {
        using var squashed = new MemoryStream();
        using (var gzip = new GZipStream(squashed, CompressionLevel.Optimal)) gzip.Write(Encoding.UTF8.GetBytes(text));
        return squashed.ToArray();
    }
}
