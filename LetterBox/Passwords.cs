using System.Security.Cryptography;

namespace LetterBox;
internal static class Passwords
{
    private const string Prefix = "pbkdf2-sha256-v1$";
    private static byte[] Hash(string password, byte[] salt) => Rfc2898DeriveBytes.Pbkdf2(password, salt, 600000, HashAlgorithmName.SHA256, 32);
    internal static string Encode(string password)
    {
        byte[] salt = RandomNumberGenerator.GetBytes(16);
        return Prefix + Convert.ToBase64String(salt) + "$" + Convert.ToBase64String(Hash(password, salt));
    }

    internal static bool Verify(string password, string stored)
    {
        if (!stored.StartsWith(Prefix, StringComparison.Ordinal))
            return password == stored;
        var parts = stored[Prefix.Length..].Split('$');
        if (parts.Length != 2)
            return false;
        try
        {
            return CryptographicOperations.FixedTimeEquals(Convert.FromBase64String(parts[1]), Hash(password, Convert.FromBase64String(parts[0])));
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
