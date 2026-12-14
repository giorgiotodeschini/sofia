using System.Security.Cryptography;
using Microsoft.AspNetCore.Identity;

namespace IdentityAndStaff.IntegrationTests.Infrastructure;

/// <summary>
/// Computes the code a standard authenticator app shows for a shared key: RFC 6238 TOTP, HMAC-SHA1, 30-second step,
/// 6 digits. Identity validates these codes but does not generate them server-side (design D5).
/// </summary>
internal static class AuthenticatorApp
{
    private const string Base32Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";

    public static string CodeFor(string sharedKey, DateTimeOffset now)
    {
        var counter = now.ToUnixTimeSeconds() / 30;
        var counterBytes = BitConverter.GetBytes(counter);
        if (BitConverter.IsLittleEndian)
        {
            Array.Reverse(counterBytes);
        }

        var hash = HMACSHA1.HashData(DecodeBase32(sharedKey), counterBytes);
        var offset = hash[^1] & 0x0F;
        var binary = ((hash[offset] & 0x7F) << 24) | (hash[offset + 1] << 16) | (hash[offset + 2] << 8) | hash[offset + 3];
        return (binary % 1_000_000).ToString("D6");
    }

    /// <summary>Current code for the account, read from its stored authenticator key.</summary>
    public static async Task<string> CurrentCodeAsync(UserManager<Domain.Accounts.ApplicationUser> users, Domain.Accounts.ApplicationUser user) =>
        CodeFor(await users.GetAuthenticatorKeyAsync(user) ?? throw new InvalidOperationException("No authenticator key."), DateTimeOffset.UtcNow);

    private static byte[] DecodeBase32(string input)
    {
        var bits = 0;
        var value = 0;
        var output = new List<byte>();
        foreach (var character in input.TrimEnd('=').ToUpperInvariant())
        {
            value = (value << 5) | Base32Alphabet.IndexOf(character, StringComparison.Ordinal);
            bits += 5;
            if (bits >= 8)
            {
                output.Add((byte)((value >> (bits - 8)) & 0xFF));
                bits -= 8;
            }
        }

        return output.ToArray();
    }
}
