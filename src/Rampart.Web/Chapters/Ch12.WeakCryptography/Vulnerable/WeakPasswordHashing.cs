using System.Security.Cryptography;
using System.Text;

namespace Rampart.Web.Chapters.Ch12.Vulnerable;

// VULNERABLE VERSION. Deliberately insecure code, for the Lab only.
public static class WeakPasswordHashing
{
    #region book: weak-hash-vulnerable
    // Passwords are protected with MD5: a very fast hash function with no salt. It is fit for
    // checking a file's integrity, not for protecting passwords. Two flaws together:
    // identical passwords give the same hash (no salt), and billions of words a second can be tried.
    public static string Hash(string password)
    {
        // STEP 1: the password is turned into bytes.
        byte[] passwordBytes = Encoding.UTF8.GetBytes(password);

        // STEP 2: compute the MD5 hash, with no salt and in an instant.
        byte[] hashBytes = MD5.HashData(passwordBytes);

        // STEP 3: the hash is written in hexadecimal. The same password always gives the same string.
        string hash = Convert.ToHexString(hashBytes);
        return hash;
    }
    #endregion
}
