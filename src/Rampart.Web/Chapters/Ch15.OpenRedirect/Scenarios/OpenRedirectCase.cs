using Rampart.Web.Lab;

namespace Rampart.Web.Chapters.Ch15.Scenarios;

// Case 15.1: after sign-in, the Rampart sign-in takes the user back to the address written in ReturnUrl.
// A bait email takes the victim to the real sign-in with a ReturnUrl pointing to the attacker's site.
public sealed class OpenRedirectCase : Ch15Case
{
    public override string Slug => "open-redirect";
    public override IReadOnlyList<string> LabUsers => ["lumen"];
    public override string Title => "Open redirect";
    public override string Summary =>
        "A bait email takes Lumen Optics to the real Rampart sign-in, but with a return address pointing to the attacker's site: in the vulnerable version, after sign-in, Rampart sends it there.";
    public override string BookReference => "chapter 15, case 15.1";
    public override CodeLocation VulnerableCode => new("Ch15.OpenRedirect/Vulnerable/RedirectApi.cs", "open-redirect-vulnerable");
    public override CodeLocation SecureCode => new("Ch15.OpenRedirect/Secure/RedirectApi.cs", "open-redirect-secure");

    private static readonly IReadOnlyList<string> Steps =
    [
        "After signing in you are in the portal as Lumen Optics. Now play the attacker: open a new tab at `https://localhost:5002/panel` (the attacker's site, on another port) and press \"Send the bait email\".",
        "Go back to the Rampart tab and open \"Fake mailbox\": there is the email \"Your October invoice is ready\", which looks like it comes from Paper & Co. Look at the link: it starts with the real Rampart address, `https://localhost:5001/login`, but after `returnUrl=` there is the attacker's address.",
        "Click the link: the real Rampart sign-in page opens. Sign in as lumen (the fields are already filled in) and press \"Sign in\".",
        "Look at where the browser takes you.",
    ];

    public override ManualTrial Trial => new(
        Username: "lumen",
        StartPath: "/portal",
        Vulnerable: new TrialInstructions(
            Steps,
            Expected: "After sign-in the browser leaves Rampart and lands on `https://localhost:5002/session-expired`: a page that imitates Rampart and asks for the credentials again. If you type them and press \"Sign in\", the page shows that the attacker received them.",
            Proves: "Rampart sends the user to the return address without checking it. The victim started from a real Rampart link and did a real sign-in: that is why they trust the page that follows.",
            Breakpoint: new BreakpointHint(
                File: "Chapters/Ch15.OpenRedirect/Vulnerable/RedirectApi.cs",
                Line: "on the `IResult response = Results.Redirect(target);` line, in the `open-redirect-vulnerable` region",
                Watch:
                [
                    "`target` is the attacker's address: it comes from the form's hidden ReturnUrl field, that is, from the email link.",
                    "`Results.Redirect` sends the browser to any address, even outside the site.",
                ])),
        Secure: new TrialInstructions(
            Steps,
            Expected: "After sign-in you stay on Rampart, on the home page: the outside address written in the link was ignored.",
            Proves: "The secure version accepts as a return address only a page inside the site; anything else becomes the home page.",
            Breakpoint: new BreakpointHint(
                File: "Chapters/Ch15.OpenRedirect/Secure/RedirectApi.cs",
                Line: "on the `string safeUrl = SafeReturnUrl(returnUrl);` line, in the `open-redirect-secure` region",
                Watch:
                [
                    "`returnUrl` is the attacker's address, but `safeUrl` is `/`: it does not start with a single slash, so it is not internal.",
                    "`Results.LocalRedirect` would reject an outside address anyway.",
                ])));

    public override Task RunAsync(CodeVariant variant, AttackRun run, LabContext context, CancellationToken ct)
    {
        run.Failed("This case is tried by hand: follow the steps on the chapter page.");
        return Task.CompletedTask;
    }
}
