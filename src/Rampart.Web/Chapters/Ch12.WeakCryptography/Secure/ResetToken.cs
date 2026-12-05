using System.Security.Cryptography;
using System.Text;

namespace Rampart.Web.Chapters.Ch12.Secure;

// SECURE VERSION (case 12.2).
// A password reset code (or any "throwaway" secret) must be impossible
// to guess. Not an ordinary random number generator, designed for simulations, but
// a cryptographic generator. Also, the database does not store the code in clear text, but its
// hash: that way, even whoever reads the database cannot use other people's codes.
public static class ResetToken
{
    private const int TokenBytes = 32;   // 256 bits of randomness: it cannot be guessed

    public sealed record Issued(string Token, string StoredHash);

    #region book: token-secure
    // Generates a secure random code and the hash to save. The code goes to the user (in the email),
    // the hash stays in the database. Hashes will be compared, never the codes in clear text.
    public static Issued Create()
    {
        // STEP 1: 32 random bytes from a cryptographic generator. There is no seed to guess:
        // RandomNumberGenerator takes randomness from the operating system, which collects it from
        // unpredictable events (hardware noise, tiny timings of disks, network and processor) and
        // mixes it with cryptographic algorithms. Two calls always give different results, and the
        // possible codes are 2^256: a number with 78 digits.
        byte[] randomBytes = RandomNumberGenerator.GetBytes(TokenBytes);

        // STEP 2: turn them into a string to put in the email link.
        string token = Base64Url(randomBytes);

        // STEP 3: the database stores only the hash of the code, not the code.
        string storedHash = HashOf(token);
        Issued issued = new Issued(token, storedHash);
        return issued;
    }

    // Verifies a received code against the saved hash, in constant time.
    public static bool Matches(string token, string storedHash)
    {
        // STEP 1: compute the hash of the received code.
        string actualHash = HashOf(token);
        byte[] actual = Convert.FromHexString(actualHash);
        byte[] expected = Convert.FromHexString(storedHash);

        // STEP 2: compare the two hashes in constant time.
        bool matches = CryptographicOperations.FixedTimeEquals(actual, expected);
        return matches;
    }

    private static string HashOf(string token)
    {
        // The SHA-256 hash of the code, written in hexadecimal.
        byte[] tokenBytes = Encoding.UTF8.GetBytes(token);
        byte[] hashBytes = SHA256.HashData(tokenBytes);
        string hash = Convert.ToHexString(hashBytes);
        return hash;
    }
    #endregion

    // Base64 suitable for web addresses (without +, / and =).
    private static string Base64Url(byte[] bytes)
    {
        string base64 = Convert.ToBase64String(bytes);
        string urlSafe = base64.Replace('+', '-').Replace('/', '_').TrimEnd('=');
        return urlSafe;
    }
}
