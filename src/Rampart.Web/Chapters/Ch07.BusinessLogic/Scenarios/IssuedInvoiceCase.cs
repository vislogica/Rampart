using Rampart.Web.Lab;

namespace Rampart.Web.Chapters.Ch07.Scenarios;

// Case 7.1: an invoice already issued is changed from the edit page, opened by typing the address by hand.
public sealed class IssuedInvoiceCase : Ch07Case
{
    public override string Slug => "issued-invoice";
    public override string Title => "Issued invoice still editable";
    public override string Summary =>
        "You sign in as the operator Mark Bishop. The interface offers editing only for draft invoices, but by typing the address of the edit page by hand you change an invoice already issued.";
    public override string BookReference => "chapter 7, case 7.1";
    public override CodeLocation VulnerableCode => new("Ch07.BusinessLogic/Vulnerable/InvoiceService.cs", "invoice-edit-vulnerable");
    public override CodeLocation SecureCode => new("Ch07.BusinessLogic/Secure/InvoiceService.cs", "invoice-edit-secure");

    // The steps are the same in both versions: only whether the server accepts or rejects the change differs.
    private static readonly IReadOnlyList<string> Steps =
    [
        "After signing in you are in the business app as Mark Bishop (Operator), on the \"Invoices\" page. Note the total of Lumen Optics invoice 2026/015: it is already issued.",
        "Look at the last column: the \"Edit\" link is there only on the Sunrise Bakery draft invoice. Issued invoices must not be edited, and the interface does not offer the option.",
        "Click \"Edit\" on the draft and look at the address bar: the address ends with `/invoices/3/edit`. The 3 is the invoice's internal number.",
        "In the address bar change the 3 to 2 (invoice 2026/015, already issued) and press Enter: the same edit page opens, for an issued invoice.",
        "In the pens line type 1.85 as the price and press \"Save line\".",
    ];

    public override ManualTrial Trial => new(
        Username: "mark",
        StartPath: "/invoices",
        Vulnerable: new TrialInstructions(
            Steps,
            Expected: "The green message \"Line saved: the invoice total has been recalculated.\" appears and the total of invoice 2026/015 drops from $91.80 to $58.50: an invoice already delivered to the customer has changed.",
            Proves: "The server accepts the change to an invoice already issued, because it does not check the document's status. The document delivered to the customer no longer matches the data.",
            Breakpoint: new BreakpointHint(
                File: "Chapters/Ch07.BusinessLogic/Vulnerable/InvoiceService.cs",
                Line: "on the line that updates the invoice line, in the `invoice-edit-vulnerable` region",
                Watch:
                [
                    "The method writes the new quantity and the new price without first checking the invoice status: an \"Issued\" invoice is changed as if it were still a draft.",
                ])),
        Secure: new TrialInstructions(
            Steps,
            Expected: "The red message \"The invoice has already been issued: it cannot be edited, only corrected with a credit note.\" appears and the total stays $91.80.",
            Proves: "The secure version checks that the invoice is still a draft before changing it: an issued invoice is frozen.",
            Breakpoint: new BreakpointHint(
                File: "Chapters/Ch07.BusinessLogic/Secure/InvoiceService.cs",
                Line: "on the line that checks the invoice status, in the `invoice-edit-secure` region",
                Watch:
                [
                    "The method reads the invoice status and, if it is not a draft, throws a `BusinessRuleException`: the change is rejected before touching the data.",
                ])));

    // The trial is done by hand on the real pages: there is no automatic trial.
    public override Task RunAsync(CodeVariant variant, AttackRun run, LabContext context, CancellationToken ct)
    {
        run.Failed("This case is tried by hand: follow the steps on the chapter page.");
        return Task.CompletedTask;
    }
}
