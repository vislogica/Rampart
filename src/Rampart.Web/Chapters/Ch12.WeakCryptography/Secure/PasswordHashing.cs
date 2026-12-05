using System.Security.Cryptography;

namespace Rampart.Web.Chapters.Ch12.Secure;

// SECURE VERSION (case 12.1).
// Passwords are never stored in clear text, nor with a fast hash function like plain
// MD5 or SHA-256. A function designed for passwords is used, which is slow on
// purpose and uses a different random value for every user (the "salt"), so two equal passwords
// produce different results and trying them one by one costs a great deal.
public static class PasswordHashing
{
    #region book: password-hash-secure
    // The developer decides the three settings, here in the code.
    private const int SaltSize = 16;        // the salt: 16 random bytes, different for every password
    private const int KeySize = 32;         // the fingerprint length: 32 bytes
    // How many times the computation is repeated. 600,000 is the value OWASP recommends for PBKDF2 with
    // SHA-256 (Password Storage Cheat Sheet): it should be reviewed now and then and raised as computers
    // get faster.
    private const int Iterations = 600_000;

    // Computes the hash of a password with PBKDF2 (SHA-256): random salt + many iterations.
    // The result keeps iterations, salt and hash together: all of it is needed to verify later.
    public static string Hash(string password)
    {
        // STEP 1: a random salt, different for every password.
        byte[] salt = RandomNumberGenerator.GetBytes(SaltSize);

        // STEP 2: the hash is computed with PBKDF2 on the password plus the salt, repeating the computation
        // 600,000 times: each round starts again from the result of the round before.
        byte[] hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, KeySize);

        // STEP 3: save iterations, salt and hash together, separated by a dot.
        // For example: 600000.27fvr...==.y4Kq...= (the salt is not secret: it is needed for verification).
        string saltText = Convert.ToBase64String(salt);
        string hashText = Convert.ToBase64String(hash);
        string stored = $"{Iterations}.{saltText}.{hashText}";
        return stored;
    }

    // Verifies a password against a saved hash, comparing the bytes in constant time,
    // so the response time does not reveal how many characters were right.
    public static bool Verify(string password, string stored)
    {
        // STEP 1: split the three saved parts: iterations, salt and hash. The number of
        // iterations is read from here, not from the constant: that way passwords saved years ago, with
        // fewer iterations, still verify.
        string[] parts = stored.Split('.');
        if (parts.Length != 3)
        {
            return false;
        }
        bool iterationsAreValid = int.TryParse(parts[0], out int iterations);
        if (!iterationsAreValid)
        {
            return false;
        }
        byte[] salt = Convert.FromBase64String(parts[1]);
        byte[] expected = Convert.FromBase64String(parts[2]);

        // STEP 2: recompute the hash of the typed password, with the same salt and the same iterations.
        byte[] actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, expected.Length);

        // STEP 3: compare the two hashes in constant time.
        bool isCorrect = CryptographicOperations.FixedTimeEquals(actual, expected);
        return isCorrect;
    }
    #endregion
}
