using Rampart.Web.Lab;

namespace Rampart.Web.Chapters.Ch07.Scenarios;

// Case 7.3: a cancelled order moves to "shipped" from a page left open, skipping the lifecycle rules.
public sealed class SkippedStateCase : Ch07Case
{
    public override string Slug => "skipped-state";
    public override string Title => "Skipped state";
    public override string Summary =>
        "You sign in as the operator Mark Bishop. The interface offers only the allowed status changes, but a page left open offers the old ones: with two tabs you ship an order already cancelled.";
    public override string BookReference => "chapter 7, case 7.3";
    public override CodeLocation VulnerableCode => new("Ch07.BusinessLogic/Vulnerable/OrderService.cs", "order-status-vulnerable");
    public override CodeLocation SecureCode => new("Ch07.BusinessLogic/Secure/OrderService.cs", "order-status-secure");

    private static readonly IReadOnlyList<string> Steps =
    [
        "After signing in you are in the business app as Mark Bishop (Operator). Open \"Orders\" and then Northside Hardware's order ORD-2026-0106: it is a draft.",
        "Press \"Approve\". The order becomes \"Approved\" and the buttons become \"Ship\" and \"Cancel order\".",
        "Open the same order in a second tab: right-click the browser tab, then \"Duplicate\". Imagine it is a colleague's desk.",
        "In the second tab press \"Cancel order\": the order is \"Cancelled\" and the buttons disappear, because a cancelled order goes no further.",
        "Go back to the first tab without reloading it: it still shows \"Approved\" with the \"Ship\" button. Press it.",
    ];

    public override ManualTrial Trial => new(
        Username: "mark",
        StartPath: "/orders",
        Vulnerable: new TrialInstructions(
            Steps,
            Expected: "The green message \"Order status updated.\" appears and ORD-2026-0106 shows as \"Shipped\": a cancelled order went out anyway.",
            Proves: "The server writes the status it receives, without checking whether the change is allowed from the current status: it trusts the buttons the page was showing.",
            Breakpoint: new BreakpointHint(
                File: "Chapters/Ch07.BusinessLogic/Vulnerable/OrderService.cs",
                Line: "on the line that writes the new status, in the `order-status-vulnerable` region",
                Watch:
                [
                    "The method saves the status that arrived in the request directly, without comparing it with the current status: it goes from \"Cancelled\" to \"Shipped\".",
                ])),
        Secure: new TrialInstructions(
            Steps,
            Expected: "The red message \"Change not allowed: from \"Cancelled\" to \"Shipped\".\" appears and the order stays \"Cancelled\".",
            Proves: "The secure version reads the current status again from the database and checks that the change is among the allowed ones: it does not trust the page.",
            Breakpoint: new BreakpointHint(
                File: "Chapters/Ch07.BusinessLogic/Secure/OrderService.cs",
                Line: "on the line that checks the status change, in the `order-status-secure` region",
                Watch:
                [
                    "The method reads the current status (\"Cancelled\") and checks that the new status may follow it: from \"Cancelled\" you go nowhere, so it throws a `BusinessRuleException`.",
                ])));

    public override Task RunAsync(CodeVariant variant, AttackRun run, LabContext context, CancellationToken ct)
    {
        run.Failed("This case is tried by hand: follow the steps on the chapter page.");
        return Task.CompletedTask;
    }
}
