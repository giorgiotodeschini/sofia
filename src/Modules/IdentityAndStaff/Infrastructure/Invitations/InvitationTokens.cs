using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;

namespace IdentityAndStaff.Infrastructure.Invitations;

/// <summary>Generates invitation tokens: 256 random bits, URL-safe, stored only as a SHA-256 hash (design D3).</summary>
internal static class InvitationTokens
{
    private const int TokenBytes = 32;

    public static (string Token, string Hash) Generate()
    {
        var token = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(TokenBytes));
        return (token, Hash(token));
    }

    public static string Hash(string token) =>
        Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
