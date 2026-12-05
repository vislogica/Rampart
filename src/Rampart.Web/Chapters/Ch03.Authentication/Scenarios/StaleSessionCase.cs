using Rampart.Web.Lab;

namespace Rampart.Web.Chapters.Ch03.Scenarios;

// Case 3.2: a deactivated user stays signed in, because the session is not checked again.
public sealed class StaleSessionCase : Ch03Case
{
    public override string Slug => "stale-session";
    public override string Title => "The session that never dies";
    public override string Summary =>
        "Lumen Optics is signed in to the portal. From another window the administrator Anna Reed deactivates it, then Lumen Optics reloads the page.";
    public override string BookReference => "chapter 3, case 3.2";
    public override CodeLocation VulnerableCode => new("Ch03.Authentication/Vulnerable/SessionValidator.cs", "session-vulnerable");
    public override CodeLocation SecureCode => new("Ch03.Authentication/Secure/SessionValidator.cs", "session-secure");

    // The steps are the same in both versions: only the server's answer changes.
    private static readonly IReadOnlyList<string> Steps =
    [
        "After signing in you are in the Lumen Optics portal. Leave this window open.",
        "Open a private (incognito) browser window (in Chrome and Edge: Ctrl+Shift+N) and go to `https://localhost:5001/login`. Sign in as `anna` (Anna Reed, administrator of Paper & Co.), with the same password.",
        "In the menu on the left open \"Users\" and press \"Deactivate\" on the Lumen Optics row. This is what you do when a customer ends the contract or an employee leaves the company.",
        "Go back to the first window, the Lumen Optics one, and reload the page with F5.",
    ];

    public override ManualTrial Trial => new(
        Username: "lumen",
        StartPath: "/portal",
        Vulnerable: new TrialInstructions(
            Steps,
            Expected: "The page reloads and Lumen Optics still sees its orders and invoices. The user is deactivated, but its session keeps working.",
            Proves: "The server trusts the session cookie and does not check the user again. Someone who was shut out stays inside until the cookie expires: in Rampart, up to 8 hours.",
            Breakpoint: new BreakpointHint(
                File: "Chapters/Ch03.Authentication/Vulnerable/SessionValidator.cs",
                Line: "on the STEP 1 line, `bool isValid = true;`",
                Watch:
                [
                    "Visual Studio stops once for every request the page makes, styles and images included: that is normal, continue with F5.",
                    "`user` is Lumen Optics, read from the cookie: no line checks in the database whether it is still active.",
                ])),
        Secure: new TrialInstructions(
            Steps,
            Expected: "The sign-in page opens: the Lumen Optics session is no longer valid. If you try to sign in again as lumen, \"Incorrect username or password.\" appears.",
            Proves: "On every request the server reads the user again from the database: as soon as it is deactivated, the old cookie stops working.",
            Breakpoint: new BreakpointHint(
                File: "Chapters/Ch03.Authentication/Secure/SessionValidator.cs",
                Line: "on the STEP 2 line, `AppUser? currentUser = await users.FindByIdAsync(userId.Value);`",
                Watch:
                [
                    "Visual Studio stops once for every request the page makes, styles and images included: that is normal.",
                    "`userId` is the Lumen Optics number, taken from the cookie.",
                    "After F10, `currentUser.IsActive` is false: at STEP 3 the method returns false and the session is closed.",
                ])));
}
