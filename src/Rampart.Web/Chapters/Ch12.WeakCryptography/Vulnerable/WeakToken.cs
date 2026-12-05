namespace Rampart.Web.Chapters.Ch12.Vulnerable;

// VULNERABLE VERSION. Deliberately insecure code, for the Lab only.
public static class WeakToken
{
    #region book: weak-token-vulnerable
    // The reset code is generated with System.Random, a generator designed for simulations, not
    // for secrets. System.Random does not draw numbers "by chance": it computes them with a formula, starting
    // from an initial number, the seed. Same seed, same sequence of numbers, always and on every computer.
    // Here the seed is the time of the request, to the second: whoever roughly knows it repeats the same computation.
    public static string Create(long unixSeconds)
    {
        // STEP 1: the seed is the time of the request, in seconds since 1970.
        // For example, on 10/23/2026 at 10:15:30 AM (UTC) the seed is 1792750530.
        int seed = (int)unixSeconds;
        Random random = new Random(seed);

        // STEP 2: from the seed the formula computes an 8-digit number, the reset code.
        // With the seed 1792750530 it always gives 62422782: for the server today, and for the attacker tomorrow.
        int number = random.Next(0, 100_000_000);
        string token = number.ToString("D8");
        return token;
    }
    #endregion
}
