using System.Globalization;
using System.Security.Cryptography;
using Orchestra.Contracts.Security;

namespace Orchestra.Component.Security.Hasher;

public sealed class Pbkdf2PasswordHasher(int iterations = 210_000, int saltSize = 16, int hashSize = 32) : IPasswordHasher
{
    private const string Prefix = "$pbkdf2-sha512$";

    public int Iterations { get; } = iterations >= 10_000
        ? iterations
        : throw new ArgumentOutOfRangeException(nameof(iterations), "Iterations must be at least 10,000.");

    public string Hash(string plainPassword)
    {
        ArgumentException.ThrowIfNullOrEmpty(plainPassword);

        var salt = RandomNumberGenerator.GetBytes(saltSize);
        var hash = Rfc2898DeriveBytes.Pbkdf2(
            plainPassword,
            salt,
            Iterations,
            HashAlgorithmName.SHA512,
            hashSize);

        return $"{Prefix}i={Iterations.ToString(CultureInfo.InvariantCulture)}${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";
    }

    public bool Verify(string hashedPassword, string plainPassword)
    {
        if (string.IsNullOrEmpty(hashedPassword) || string.IsNullOrEmpty(plainPassword))
            return false;

        if (!TryParseHash(hashedPassword, out var iterations, out var salt, out var expectedHash))
            return false;

        var actualHash = Rfc2898DeriveBytes.Pbkdf2(
            plainPassword,
            salt,
            iterations,
            HashAlgorithmName.SHA512,
            expectedHash.Length);

        return CryptographicOperations.FixedTimeEquals(actualHash, expectedHash);
    }

    public bool NeedsRehash(string hashedPassword)
    {
        if (string.IsNullOrEmpty(hashedPassword))
            return true;

        if (!TryParseHash(hashedPassword, out var iterations, out _, out var hash))
            return true;

        return iterations < Iterations || hash.Length < hashSize;
    }

    private static bool TryParseHash(string encoded, out int iterations, out byte[] salt, out byte[] hash)
    {
        iterations = 0;
        salt = [];
        hash = [];

        if (!encoded.StartsWith(Prefix, StringComparison.Ordinal))
            return false;

        var parts = encoded[Prefix.Length..].Split('$');
        if (parts.Length != 3 || !parts[0].StartsWith("i=", StringComparison.Ordinal))
            return false;

        if (!int.TryParse(parts[0][2..], NumberStyles.None, CultureInfo.InvariantCulture, out iterations) || iterations <= 0)
            return false;

        try
        {
            salt = Convert.FromBase64String(parts[1]);
            hash = Convert.FromBase64String(parts[2]);
            return salt.Length > 0 && hash.Length > 0;
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
