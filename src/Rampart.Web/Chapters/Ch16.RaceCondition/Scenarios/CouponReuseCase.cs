using Rampart.Web.Lab;

namespace Rampart.Web.Chapters.Ch16.Scenarios;

// Case 16.1: the same single-use coupon applied from two tabs at the same moment.
public sealed class CouponReuseCase : Ch16Case
{
    public override string Slug => "coupon-reuse";
    public override IReadOnlyList<string> LabUsers => ["lumen"];
    public override string Title => "Discount coupon used more than once";
    public override string Summary =>
        "Lumen Optics applies the same single-use coupon from two tabs, a few moments apart: the vulnerable version accepts it both times, the secure one only once.";
    public override string BookReference => "chapter 16, case 16.1";
    public override CodeLocation VulnerableCode => new("Ch16.RaceCondition/Vulnerable/RaceApi.cs", "coupon-vulnerable");
    public override CodeLocation SecureCode => new("Ch16.RaceCondition/Secure/RaceApi.cs", "coupon-secure");

    private static readonly IReadOnlyList<string> Steps =
    [
        "After signing in you are in the portal as Lumen Optics, in your order ORD-2026-0105, a draft. Note the total. Below the lines there is the \"Coupon\" field.",
        "Open the same order in a second tab: right-click the browser tab › \"Duplicate\".",
        "In both tabs type `WELCOME10` in the coupon field: it is a 10% coupon that can be used only once.",
        "Press \"Apply coupon\" in the first tab and, within 3 seconds, in the second. In the Lab the coupon check takes 3 seconds: the window is widened on purpose, so you can open it by hand.",
    ];

    public override ManualTrial Trial => new(
        Username: "lumen",
        StartPath: "/portal/orders/5",
        Vulnerable: new TrialInstructions(
            Steps,
            Expected: "Both tabs say \"Coupon WELCOME10 applied\" and, after you reload the order, there are two \"Coupon discount WELCOME10 (10%)\" lines: the single-use coupon counted twice.",
            Proves: "The check \"is the coupon free?\" and the write \"now it is used\" are two separate steps. Two requests arriving together both pass the check before either of them writes.",
            Breakpoint: new BreakpointHint(
                File: "Chapters/Ch16.RaceCondition/Vulnerable/RaceApi.cs",
                Line: "on the `bool alreadyUsed = ...` line, in the `coupon-vulnerable` region",
                Watch:
                [
                    "The debugger stops twice on this line, once per tab, and both times `alreadyUsed` is false: neither request has written yet.",
                ])),
        Secure: new TrialInstructions(
            Steps,
            Expected: "The first tab says \"Coupon WELCOME10 applied\", the second \"The coupon WELCOME10 is not valid or has already been used.\". The order has only one discount line.",
            Proves: "Check and write live in the same SQL statement, which the database runs all at once: even with the same 3-second window, only one request finds the coupon free.",
            Breakpoint: new BreakpointHint(
                File: "Chapters/Ch16.RaceCondition/Secure/RaceApi.cs",
                Line: "on the `int changedRows = ...` line, in the `coupon-secure` region",
                Watch:
                [
                    "`changedRows` is 1 for the first request and 0 for the second: the `AND IsUsed = 0` condition no longer finds the coupon free.",
                ])));

    public override Task RunAsync(CodeVariant variant, AttackRun run, LabContext context, CancellationToken ct)
    {
        run.Failed("This case is tried by hand: follow the steps on the chapter page.");
        return Task.CompletedTask;
    }
}
