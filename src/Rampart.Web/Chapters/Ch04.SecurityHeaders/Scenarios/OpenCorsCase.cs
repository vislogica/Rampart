using Rampart.Web.Lab;

namespace Rampart.Web.Chapters.Ch04.Scenarios;

// Case 4.2: the server lets any site read the signed-in user's data (open CORS).
public sealed class OpenCorsCase : Ch04Case
{
    public override string Slug => "open-cors";
    public override string Title => "CORS too open";
    public override string Summary =>
        "You sign in as Lumen Optics. An outside site tries to read your portal summary from your browser: with open CORS it succeeds.";
    public override string BookReference => "chapter 4, case 4.2";
    public override CodeLocation VulnerableCode => new("Ch04.SecurityHeaders/Vulnerable/CorsHeaders.cs", "cors-vulnerable");
    public override CodeLocation SecureCode => new("Ch04.SecurityHeaders/Secure/CorsHeaders.cs", "cors-secure");

    // The steps are the same in both versions: only whether the page shows the data or the error changes.
    private static readonly IReadOnlyList<string> Steps =
    [
        "After signing in you are in the Lumen Optics portal. Leave this window open: you are signed in, and your browser holds the Rampart session cookie.",
        "In a new browser tab go to the address of the attacker's site: `https://localhost:5002/bank`. It is another site (port 5002), not Rampart.",
        "The attacker's page immediately tries to read your portal summary (credit limit and invoices), using the cookie in your browser. Look at what appears in the gray box.",
    ];

    public override ManualTrial Trial => new(
        Username: "lumen",
        StartPath: "/portal",
        Vulnerable: new TrialInstructions(
            Steps,
            Expected: "Your data appears in the box: name, tax ID, credit limit and the list of invoices. The attacker's site read it from your browser.",
            Proves: "The server gives permission to any site and lets cookies be sent. The attacker's JavaScript reads Lumen Optics' confidential data as if it were the portal itself.",
            Breakpoint: new BreakpointHint(
                File: "Chapters/Ch04.SecurityHeaders/Vulnerable/CorsHeaders.cs",
                Line: "on the STEP 2 line, `http.Response.Headers.AccessControlAllowOrigin = origin;`",
                Watch:
                [
                    "`origin` is `https://localhost:5002`, the attacker's site: the code gives that same address back as the permission.",
                    "In the developer tools (F12), Network tab, the response for `/portal/api/status` carries `Access-Control-Allow-Origin: https://localhost:5002`.",
                ])),
        Secure: new TrialInstructions(
            Steps,
            Expected: "An error message appears in the box: the browser blocked the read. The attacker's site sees no data.",
            Proves: "The server gives permission only to the allowed site (www.paperco.example). To any other site it does not answer with the permission, and the browser does not let it read the data.",
            Breakpoint: new BreakpointHint(
                File: "Chapters/Ch04.SecurityHeaders/Secure/CorsHeaders.cs",
                Line: "on the STEP 2 line, `bool originIsAllowed = origin == AllowedOrigin;`",
                Watch:
                [
                    "`origin` is `https://localhost:5002` and `AllowedOrigin` is `https://www.paperco.example`: `originIsAllowed` is false, so no permission is added.",
                    "In the Console tab of the attacker's site the browser's CORS error appears.",
                ])));

    // The trial is done by hand on the real pages: there is no automatic trial.
    public override Task RunAsync(CodeVariant variant, AttackRun run, LabContext context, CancellationToken ct)
    {
        run.Failed("This case is tried by hand: follow the steps on the chapter page.");
        return Task.CompletedTask;
    }
}
