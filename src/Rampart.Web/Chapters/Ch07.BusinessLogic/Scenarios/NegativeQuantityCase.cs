using Rampart.Web.Lab;

namespace Rampart.Web.Chapters.Ch07.Scenarios;

// Case 7.4: a customer removes the browser check and adds a line with a negative quantity to their order.
public sealed class NegativeQuantityCase : Ch07Case
{
    public override string Slug => "negative-quantity";
    public override string Title => "Negative quantity";
    public override string Summary =>
        "You sign in to the portal as the customer Lumen Optics. The form does not let you send negative quantities, but the check is only in the browser: you remove it and add a line with a negative quantity to your order.";
    public override string BookReference => "chapter 7, case 7.4";
    public override CodeLocation VulnerableCode => new("Ch07.BusinessLogic/Vulnerable/OrderService.cs", "order-line-vulnerable");
    public override CodeLocation SecureCode => new("Ch07.BusinessLogic/Secure/OrderService.cs", "order-line-secure");

    private static readonly IReadOnlyList<string> Steps =
    [
        "After signing in you are in the portal as Lumen Optics (customer), in your order ORD-2026-0105, a draft. Note the total.",
        "In the form above the lines choose \"Black toner for laser printer\", type -50 in \"Quantity\" and press \"Add to order\". The browser blocks the submission and warns that the value must be at least 1.",
        "That check is done by the browser, and the browser is yours. Right-click the \"Quantity\" field, then \"Inspect\": F12 opens on the \"Elements\" tab with the field highlighted. Double-click `min=\"1\"`, delete it and press Enter.",
        "Go back to the page, leave -50 in the quantity and press \"Add to order\" again.",
    ];

    public override ManualTrial Trial => new(
        Username: "lumen",
        StartPath: "/portal/orders/5",
        Vulnerable: new TrialInstructions(
            Steps,
            Expected: "The green message \"Item added to the order.\" appears and the total becomes -$3,072.00: the line with -50 toners counts as a huge discount.",
            Proves: "The browser check comes off in two clicks, and the server does not check that the quantity is positive. If the order is approved, it creates a credit in the customer's favor.",
            Breakpoint: new BreakpointHint(
                File: "Chapters/Ch07.BusinessLogic/Vulnerable/OrderService.cs",
                Line: "on the line that adds the line to the order, in the `order-line-vulnerable` region",
                Watch:
                [
                    "The method inserts the line with the quantity it received, even if negative: in the total `quantity × price` becomes a negative value.",
                ])),
        Secure: new TrialInstructions(
            Steps,
            Expected: "The red message \"The quantity must be between 1 and 1000.\" appears and the total does not change: the negative quantity is rejected by the server.",
            Proves: "The secure version repeats the check on the server, which the user cannot reach: the quantity must be greater than zero, whatever the browser does.",
            Breakpoint: new BreakpointHint(
                File: "Chapters/Ch07.BusinessLogic/Secure/OrderService.cs",
                Line: "on the line that checks the quantity, in the `order-line-secure` region",
                Watch:
                [
                    "The method checks that the quantity is positive and, if it is not, throws a `BusinessRuleException` before inserting the line.",
                ])));

    public override Task RunAsync(CodeVariant variant, AttackRun run, LabContext context, CancellationToken ct)
    {
        run.Failed("This case is tried by hand: follow the steps on the chapter page.");
        return Task.CompletedTask;
    }
}
