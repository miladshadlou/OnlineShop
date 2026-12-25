using System.Security.Cryptography;
using System.Text;

namespace OnlineShop.Infrastructure.Identity;

internal static class RefreshTokenCryptography
{
    public static string GenerateToken()
    {
        // Generate 256 bits of cryptographically secure random data
        var randomBytes = RandomNumberGenerator.GetBytes(32);

        // Convert to Base64Url
        return Convert.ToBase64String(randomBytes)
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
    }

    public static string HashToken(string token)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(token);

        var tokenBytes = Encoding.UTF8.GetBytes(token);

        var hashBytes = SHA256.HashData(tokenBytes);

        return Convert.ToHexString(hashBytes);
    }
}