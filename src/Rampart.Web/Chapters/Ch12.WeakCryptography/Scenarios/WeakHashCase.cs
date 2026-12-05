using Rampart.Web.Lab;

namespace Rampart.Web.Chapters.Ch12.Scenarios;

// Case 12.1: a password protected with MD5 is found at once in a list of precomputed hashes.
// It is tried from the "Users" page: two users with the same password, then the "Database view".
public sealed class WeakHashCase : Ch12Case
{
    public override string Slug => "weak-hash";
    public override IReadOnlyList<string> LabUsers => ["anna"];
    public override string Title => "Password with a weak hash";
    public override string Summary =>
        "You add two users with the same password and look at their fingerprints in the database: with MD5 (vulnerable version) they are identical, so a ready-made list (rainbow table) finds them.";
    public override string BookReference => "chapter 12, case 12.1";
    public override CodeLocation VulnerableCode => new("Ch12.WeakCryptography/Vulnerable/WeakPasswordHashing.cs", "weak-hash-vulnerable");
    public override CodeLocation SecureCode => new("Ch12.WeakCryptography/Secure/PasswordHashing.cs", "password-hash-secure");

    private static readonly IReadOnlyList<string> Steps =
    [
        "After signing in you are in the business app as Anna Reed (Administrator), on the \"Users\" page. At the bottom there is the \"Add a user\" box.",
        "Add the user `test1` with the password `password123`.",
        "Add the user `test2` with the same password, `password123`.",
        "Open \"Database view\" in the menu: it is the users table as whoever stole the database would see it. Compare the `PasswordHash` column of the `test1` and `test2` rows.",
    ];

    public override ManualTrial Trial => new(
        Username: "anna",
        StartPath: "/users",
        Vulnerable: new TrialInstructions(
            Steps,
            Expected: "The two fingerprints are identical (`482C811DA5D5B4BC6D497FFA98491E38`): with MD5 the same password always gives the same result, for every user and on every site.",
            Proves: "An attacker can prepare, once, a list of common passwords with their MD5 hash (a rainbow table) and, after stealing the hash from the database, find the password with a simple lookup, without computing anything.",
            Breakpoint: new BreakpointHint(
                File: "Chapters/Ch12.WeakCryptography/Vulnerable/WeakPasswordHashing.cs",
                Line: "on the `byte[] hashBytes = MD5.HashData(passwordBytes);` line, in the `weak-hash-vulnerable` region",
                Watch:
                [
                    "`hashBytes` is the same on every call with the same password: there is no salt to make it different.",
                ])),
        Secure: new TrialInstructions(
            Steps,
            Expected: "The two fingerprints are different: each has the form `600000.salt.fingerprint`, with a different random salt. The same password gives different results for every user.",
            Proves: "With PBKDF2 and a random salt for every hash, a list prepared in advance finds nothing: the only way is to recompute, and PBKDF2 is slow on purpose (600,000 iterations).",
            Breakpoint: new BreakpointHint(
                File: "Chapters/Ch12.WeakCryptography/Secure/PasswordHashing.cs",
                Line: "on the `byte[] salt = RandomNumberGenerator.GetBytes(SaltSize);` line, in the `password-hash-secure` region",
                Watch:
                [
                    "`salt` is different on every call: it is what makes the hash of two equal passwords different.",
                ])));

    public override Task RunAsync(CodeVariant variant, AttackRun run, LabContext context, CancellationToken ct)
    {
        run.Failed("This case is tried by hand: follow the steps on the chapter page.");
        return Task.CompletedTask;
    }
}
