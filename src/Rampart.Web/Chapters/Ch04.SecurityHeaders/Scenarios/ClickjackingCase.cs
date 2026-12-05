using Rampart.Web.Lab;

namespace Rampart.Web.Chapters.Ch04.Scenarios;

// Case 4.1: a Rampart page does not forbid being shown inside another site (clickjacking).
public sealed class ClickjackingCase : Ch04Case
{
    public override string Slug => "clickjacking";
    public override string Title => "Frameable page (clickjacking)";
    public override string Summary =>
        "You sign in as the administrator Anna Reed. An outside site shows the Rampart \"Users\" page, invisible under a bait button, and makes you deactivate a user with one click.";
    public override string BookReference => "chapter 4, case 4.1";
    public override CodeLocation VulnerableCode => new("Ch04.SecurityHeaders/Vulnerable/FrameHeaders.cs", "clickjacking-vulnerable");
    public override CodeLocation SecureCode => new("Ch04.SecurityHeaders/Secure/FrameHeaders.cs", "clickjacking-secure");

    // The steps are the same in both versions: only whether the frame shows the page or stays empty changes.
    private static readonly IReadOnlyList<string> Steps =
    [
        "After signing in you are in the administration panel, as Anna Reed. Leave this window open: it is your business app, already signed in.",
        "In a new browser tab go to the address of the attacker's site: `https://localhost:5002/coupon`. It is another site (port 5002), not Rampart.",
        "Check \"Show the hidden frame\": the Rampart \"Users\" page appears, faded, with Mark Bishop's \"Deactivate\" button right under the \"Claim your voucher\" button.",
        "Uncheck it again, so the frame goes back to invisible, and press \"Claim your voucher\".",
        "Go back to the first window, the \"Users\" page, and reload it: look at Mark Bishop's status.",
    ];

    public override ManualTrial Trial => new(
        Username: "anna",
        StartPath: "/users",
        Vulnerable: new TrialInstructions(
            Steps,
            Expected: "With the frame visible you see that \"Claim\" sits over \"Deactivate\". After the click, Mark Bishop shows as deactivated: your click reached the hidden page, not the bait.",
            Proves: "Rampart does not forbid being shown inside another site. The click starts from your browser, with your administrator session: to the server it is you deactivating the user, and it does it.",
            Breakpoint: new BreakpointHint(
                File: "Chapters/Ch04.SecurityHeaders/Vulnerable/FrameHeaders.cs",
                Line: "on the STEP 1 line, `response.Headers.Remove(\"X-Frame-Options\");`",
                Watch:
                [
                    "In the developer tools (F12), Network tab, open the response for `/users`: there is neither `X-Frame-Options` nor `Content-Security-Policy`. Without those two headers the browser agrees to show the page in a frame.",
                ])),
        Secure: new TrialInstructions(
            Steps,
            Expected: "When checked, the frame stays empty: the browser refuses to show the Rampart page inside another site. The click on \"Claim\" does not touch Rampart, and Mark Bishop stays active.",
            Proves: "The two headers tell the browser never to show Rampart pages inside another site. Without the frame, clickjacking has nothing to act on.",
            Breakpoint: new BreakpointHint(
                File: "Chapters/Ch04.SecurityHeaders/Secure/FrameHeaders.cs",
                Line: "on the STEP 2 line, `response.Headers.ContentSecurityPolicy = \"frame-ancestors 'none'\";`",
                Watch:
                [
                    "In the Network tab the response for `/users` now carries `X-Frame-Options: DENY` and `Content-Security-Policy: frame-ancestors 'none'`.",
                    "In the Console tab of the attacker's site the browser's error appears, refusing to show the frame.",
                ])));

    // The trial is done by hand on the real pages: there is no automatic trial.
    public override Task RunAsync(CodeVariant variant, AttackRun run, LabContext context, CancellationToken ct)
    {
        run.Failed("This case is tried by hand: follow the steps on the chapter page.");
        return Task.CompletedTask;
    }
}
