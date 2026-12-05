using Rampart.Web.Lab;

namespace Rampart.Web.Chapters.Ch15.Scenarios;

// Case 15.2: the reset link is built with the host name taken from the request, which an
// attacker forges: the link arrives in a genuine email but points to their server.
public sealed class HostHeaderCase : Ch15Case
{
    public override string Slug => "host-header";
    public override IReadOnlyList<string> LabUsers => ["anna"];
    public override string Title => "Link poisoned through the Host";
    public override string Summary =>
        "The attacker requests a reset of Anna's password, declaring their own address as the site name: in the vulnerable version the real Rampart email contains a link to their server.";
    public override string BookReference => "chapter 15, case 15.2";
    public override CodeLocation VulnerableCode => new("Ch15.OpenRedirect/Vulnerable/RedirectApi.cs", "host-header-vulnerable");
    public override CodeLocation SecureCode => new("Ch15.OpenRedirect/Secure/RedirectApi.cs", "host-header-secure");

    private static readonly IReadOnlyList<string> Steps =
    [
        "After signing in you are in the business app as Anna Reed. Now play the attacker: open a new tab at `https://localhost:5002/panel` (the attacker's site, on another port).",
        "In the \"Case 15.2\" box leave `anna` and press \"Request the reset for the victim\". The panel sends Rampart the request that \"Forgot your password?\" sends, but declares its own address as the site name (the `X-Forwarded-Host` header). A real attacker does it with their own tool; here the panel does it.",
        "Now you are the victim: go back to the Rampart tab and open \"Fake mailbox\". There is a real Rampart email, \"Reset your password\". Look at the link and click it.",
    ];

    public override ManualTrial Trial => new(
        Username: "anna",
        StartPath: "/mailbox",
        Vulnerable: new TrialInstructions(
            Steps,
            Expected: "The email link starts with `https://localhost:5002/reset-password`: it points to the attacker's site. Clicking it, you land on their page, which shows the reset code just received.",
            Proves: "Rampart builds the link with the site name that arrives in the request. The attacker chooses it, and the real Rampart email delivers the reset code to them.",
            Breakpoint: new BreakpointHint(
                File: "Chapters/Ch15.OpenRedirect/Vulnerable/RedirectApi.cs",
                Line: "on the `string host = forwardedHost ?? http.Host.Value!;` line, in the `host-header-vulnerable` region",
                Watch:
                [
                    "`forwardedHost` is `localhost:5002`: the attacker's panel wrote it in the X-Forwarded-Host header.",
                    "`link` starts with the attacker's address: it is what ends up in the email.",
                ])),
        Secure: new TrialInstructions(
            Steps,
            Expected: "The email link starts with the real Rampart address, `https://localhost:5001/reset-password`. Clicking it, you land on the Rampart page: the site name declared by the attacker was ignored.",
            Proves: "The secure version builds the link with the official address, read from configuration: nothing that arrives in the request ends up in the link.",
            Breakpoint: new BreakpointHint(
                File: "Chapters/Ch15.OpenRedirect/Secure/RedirectApi.cs",
                Line: "on the `string officialUrl = config[\"App:PublicUrl\"]!;` line, in the `host-header-secure` region",
                Watch:
                [
                    "`officialUrl` is `https://localhost:5001`, from configuration: the forged header is not even read.",
                ])));

    public override Task RunAsync(CodeVariant variant, AttackRun run, LabContext context, CancellationToken ct)
    {
        run.Failed("This case is tried by hand: follow the steps on the chapter page.");
        return Task.CompletedTask;
    }
}
