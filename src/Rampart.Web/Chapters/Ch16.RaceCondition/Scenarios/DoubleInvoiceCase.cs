using Rampart.Web.Lab;

namespace Rampart.Web.Chapters.Ch16.Scenarios;

// Case 16.2: "Create invoice" pressed from two tabs at the same moment.
public sealed class DoubleInvoiceCase : Ch16Case
{
    public override string Slug => "double-invoice";
    public override IReadOnlyList<string> LabUsers => ["mark"];
    public override string Title => "Two invoices for one order";
    public override string Summary =>
        "Mark Bishop presses \"Create invoice\" for the same order from two tabs, a few moments apart: the vulnerable version creates two invoices, the secure one only one.";
    public override string BookReference => "chapter 16, case 16.2";
    public override CodeLocation VulnerableCode => new("Ch16.RaceCondition/Vulnerable/RaceApi.cs", "double-invoice-vulnerable");
    public override CodeLocation SecureCode => new("Ch16.RaceCondition/Secure/RaceApi.cs", "double-invoice-secure");

    private static readonly IReadOnlyList<string> Steps =
    [
        "After signing in you are in the business app as Mark Bishop (Operator), in the detail of Greenfield Studio's order ORD-2026-0103, approved. At the bottom, \"Invoices for this order\" says it has no invoice yet.",
        "Open the same order in a second tab: right-click the browser tab › \"Duplicate\". Picture two colleagues, or an impatient double click.",
        "Press \"Create invoice\" in the first tab and, within 3 seconds, in the second. In the Lab, preparing the invoice takes 3 seconds, so you can open the window by hand.",
    ];

    public override ManualTrial Trial => new(
        Username: "mark",
        StartPath: "/orders/3",
        Vulnerable: new TrialInstructions(
            Steps,
            Expected: "Both tabs say \"Invoice created.\" and \"Invoices for this order\" lists two invoices for the same order.",
            Proves: "The check \"does the order already have an invoice?\" and the creation are two separate steps: two requests together do not find the invoice and both create it.",
            Breakpoint: new BreakpointHint(
                File: "Chapters/Ch16.RaceCondition/Vulnerable/RaceApi.cs",
                Line: "on the `bool invoiceExists = ...` line, in the `double-invoice-vulnerable` region",
                Watch:
                [
                    "The debugger stops twice, once per tab, and both times `invoiceExists` is false.",
                ])),
        Secure: new TrialInstructions(
            Steps,
            Expected: "The first tab says \"Invoice created.\", the second \"The order already has an invoice.\". The list shows only one invoice.",
            Proves: "The insert contains the condition \"if an invoice does not already exist\": the database runs check and write together, and the second request inserts nothing.",
            Breakpoint: new BreakpointHint(
                File: "Chapters/Ch16.RaceCondition/Secure/RaceApi.cs",
                Line: "on the `int insertedRows = ...` line, in the `double-invoice-secure` region",
                Watch:
                [
                    "`insertedRows` is 1 for the first request and 0 for the second.",
                ])));

    public override Task RunAsync(CodeVariant variant, AttackRun run, LabContext context, CancellationToken ct)
    {
        run.Failed("This case is tried by hand: follow the steps on the chapter page.");
        return Task.CompletedTask;
    }
}
