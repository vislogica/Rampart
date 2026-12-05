using Rampart.Web.Lab;

namespace Rampart.Web.Chapters.Ch03.Scenarios;

// Case 3.1: on the sign-in page many passwords are tried in a row, without the application
// blocking the attempts (brute force).
public sealed class BruteForceCase : Ch03Case
{
    public override string Slug => "brute-force";
    public override string Title => "Passwords tried one after another";
    public override string Summary =>
        "On the sign-in page the Lumen Optics password is entered wrong five times in a row, then the right one is typed.";
    public override string BookReference => "chapter 3, case 3.1";
    public override CodeLocation VulnerableCode => new("Ch03.Authentication/Vulnerable/LoginChecker.cs", "brute-force-vulnerable");
    public override CodeLocation SecureCode => new("Ch03.Authentication/Secure/LoginChecker.cs", "brute-force-secure");

    // The steps are the same in both versions: only the server's answer changes.
    private static readonly IReadOnlyList<string> Steps =
    [
        "You are on the Rampart sign-in page. As username type `lumen` and as password `guess1`, then press \"Sign in\": \"Incorrect username or password.\" appears.",
        "Repeat with the passwords `guess2`, `guess3`, `guess4` and `guess5`: five wrong attempts in a row.",
        "On the sixth attempt type the right password, `Rampart-Demo-2026`, and press \"Sign in\".",
    ];

    public override ManualTrial Trial => new(
        Username: "lumen",
        StartPath: "/portal",
        Vulnerable: new TrialInstructions(
            Steps,
            Expected: "Every wrong attempt gets the same answer, and on the sixth you are in the Lumen Optics portal. Nobody counted the failures.",
            Proves: "The server processes every attempt, with no limit. A program can try thousands a minute, with a list of common passwords, until it finds the right one.",
            Breakpoint: new BreakpointHint(
                File: "Chapters/Ch03.Authentication/Vulnerable/LoginChecker.cs",
                Line: "on the STEP 2 line, `bool passwordIsCorrect = AuthEndpoints.VerifyPassword(user, password);`",
                Watch:
                [
                    "`password` is `guess1`, then `guess2` and so on: on every attempt the code gets this far.",
                    "No variable counts the failures: the sixth attempt is treated like the first.",
                ])),
        Secure: new TrialInstructions(
            Steps,
            Expected: "The first five attempts get \"Incorrect username or password.\". On the sixth, even with the right password, \"Too many failed attempts with this username\" appears and you do not get in.",
            Proves: "The server counts failures per username and, after 5, does not even look at the password for 15 minutes. Trying thousands becomes impractical. The lock is cleared when you start a new trial.",
            Breakpoint: new BreakpointHint(
                File: "Chapters/Ch03.Authentication/Secure/LoginChecker.cs",
                Line: "on the STEP 1 line, `bool isBlocked = throttle.IsBlocked(username);`",
                Watch:
                [
                    "In the first five attempts, after F10, `isBlocked` is false: the code goes on to STEP 4, which counts the failure.",
                    "On the sixth `isBlocked` is true: the code answers at once, without reading the password.",
                ])));
}
