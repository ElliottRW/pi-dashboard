using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;

namespace PiStatus.Tests;

/// <summary>Locking a snapshot so only the password opens it.</summary>
public sealed class SnapshotLockTests : IDisposable
{
    private const string Password = "four random words here";
    private readonly DirectoryInfo folder = Directory.CreateTempSubdirectory("pi-status-");

    private string PasswordFile => Path.Combine(folder.FullName, "password");

    private string SaltFile => Path.Combine(folder.FullName, "data", "salt");

    /// <inheritdoc />
    public void Dispose() => folder.Delete(recursive: true);

    /// <summary>Unlocking with the same password gives back exactly what went in.</summary>
    [Fact]
    public void The_password_opens_it()
    {
        var locked = Open(Password).Lock("{\"temperature\":47.2}");

        Assert.Equal("{\"temperature\":47.2}", Unlock(locked, Password));
        Assert.Throws<AuthenticationTagMismatchException>(() => Unlock(locked, "some other words here"));
    }

    private SnapshotLock Open(string password)
    {
        File.WriteAllText(PasswordFile, password + "\n");
        return SnapshotLock.Open(PasswordFile, SaltFile);
    }

    // Undoes the lock step by step, the way the web page does, instead of trusting the class to check itself.
    private static string Unlock(LockedSnapshot locked, string password)
    {
        var key = Rfc2898DeriveBytes.Pbkdf2(password, Convert.FromBase64String(locked.Salt), locked.Iter, HashAlgorithmName.SHA256, 32);
        var sealedBytes = Convert.FromBase64String(locked.Ct);
        var plain = new byte[sealedBytes.Length - 16];
        using var aes = new AesGcm(key, 16);
        aes.Decrypt(Convert.FromBase64String(locked.Iv), sealedBytes.AsSpan(0, plain.Length), sealedBytes.AsSpan(plain.Length), plain);
        using var reader = new StreamReader(new GZipStream(new MemoryStream(plain), CompressionMode.Decompress), Encoding.UTF8);
        return reader.ReadToEnd();
    }

    /// <summary>The salt stays the same, so a phone that remembers its key isn't asked again after every update.</summary>
    [Fact]
    public void Keeps_its_salt_but_never_repeats_an_iv()
    {
        var first = Open(Password).Lock("same");
        var second = Open(Password).Lock("same");

        Assert.Equal(first.Salt, second.Salt);
        Assert.NotEqual(first.Iv, second.Iv);
        Assert.NotEqual(first.Ct, second.Ct);
    }

    /// <summary>Anyone can download the locked file and guess at leisure, so a short password is refused.</summary>
    [Theory]
    [InlineData("")]
    [InlineData("fifteen letters")]
    public void Refuses_a_short_password(string password)
    {
        var error = Assert.Throws<InvalidOperationException>(() => Open(password));

        Assert.Contains("at least 16", error.Message);
    }
}
