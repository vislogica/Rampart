using Rampart.Web.Lab;

namespace Rampart.Web.Chapters.Ch07.Scenarios;

// Case 7.2: the company bank account is changed and the invoices already issued change too.
public sealed class FrozenDataCase : Ch07Case
{
    public override string Slug => "frozen-data";
    public override string Title => "Data not frozen";
    public override string Summary =>
        "You sign in as the administrator Anna Reed. The document of an issued invoice reads bank account and customer from today's data: whoever changes the company bank account also changes the old invoices.";
    public override string BookReference => "chapter 7, case 7.2";
    public override string Owasp => "OWASP A06:2025 Insecure Design · A08:2025 Software or Data Integrity Failures";
    public override CodeLocation VulnerableCode => new("Ch07.BusinessLogic/Vulnerable/InvoiceService.cs", "document-vulnerable");
    public override CodeLocation SecureCode => new("Ch07.BusinessLogic/Secure/InvoiceService.cs", "document-secure");

    private static readonly IReadOnlyList<string> Steps =
    [
        "After signing in you are in the business app as Anna Reed (Administrator), on the \"Invoices\" page. Imagine her credentials have been stolen.",
        "Look at the \"Pay to bank account\" column: the invoices already issued, 2026/014 and 2026/015, show the company bank account ending in 7654.",
        "Open \"Settings\" in the menu. In the \"New pay-to bank account\" field type `ABA 000000000 ACCT 0000-0000-0000` and press \"Save bank account\". It is a legitimate operation for an administrator.",
        "The page confirms \"Company bank account updated.\" and shows the new bank account, as it should.",
        "Open \"Invoices\" and look again at the \"Pay to bank account\" column of the invoices already issued. Then click 2026/014 and look at the bank account on the document the customer receives.",
    ];

    public override ManualTrial Trial => new(
        Username: "anna",
        StartPath: "/invoices",
        Vulnerable: new TrialInstructions(
            Steps,
            Expected: "All the invoices already issued now show the new bank account, in the list and on the document: they read it from today's data, not from the data frozen at issue time.",
            Proves: "Changing a company detail also changes documents already issued. Whoever downloads the old invoice again pays into the new account (the \"bank account change\" fraud).",
            Breakpoint: new BreakpointHint(
                File: "Chapters/Ch07.BusinessLogic/Vulnerable/InvoiceService.cs",
                Line: "on the line that reads the bank account, in the `document-vulnerable` region",
                Watch:
                [
                    "The document takes the bank account from the current company settings: if the setting has changed, the document of the old invoice changes too.",
                ])),
        Secure: new TrialInstructions(
            Steps,
            Expected: "The settings show the new bank account, but the invoices already issued still show the one from the issue date: the new bank account applies only to future invoices.",
            Proves: "The secure version freezes bank account and customer on the document at issue time: an issued invoice never changes again.",
            Breakpoint: new BreakpointHint(
                File: "Chapters/Ch07.BusinessLogic/Secure/InvoiceService.cs",
                Line: "on the line that reads the frozen bank account, in the `document-secure` region",
                Watch:
                [
                    "The document takes the bank account saved on the invoice at issue time, not the one in today's settings: it stays the same even if the setting changes.",
                ])));

    public override Task RunAsync(CodeVariant variant, AttackRun run, LabContext context, CancellationToken ct)
    {
        run.Failed("This case is tried by hand: follow the steps on the chapter page.");
        return Task.CompletedTask;
    }
}
