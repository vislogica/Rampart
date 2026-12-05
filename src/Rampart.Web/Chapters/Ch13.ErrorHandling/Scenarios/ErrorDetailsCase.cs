using Rampart.Web.Lab;

namespace Rampart.Web.Chapters.Ch13.Scenarios;

// Case 13.1: an operation that fails returns the technical error message to the client,
// with database table and column names. It is tried from the "Issue the invoice" box of a draft.
public sealed class ErrorDetailsCase : Ch13Case
{
    public override string Slug => "error-details";
    public override IReadOnlyList<string> LabUsers => ["anna"];
    public override string Title => "An error that reveals too much";
    public override string Summary =>
        "You issue a draft invoice with a number already in use: the vulnerable version shows the database message in the error dialog, which reveals table and column names and server paths.";
    public override string BookReference => "chapter 13, case 13.1";
    public override CodeLocation VulnerableCode => new("Ch13.ErrorHandling/Vulnerable/ErrorHandlingApi.cs", "error-details-vulnerable");
    public override CodeLocation SecureCode => new("Ch13.ErrorHandling/Secure/ErrorHandlingApi.cs", "error-details-secure");

    private static readonly IReadOnlyList<string> Steps =
    [
        "After signing in you are in the business app as Anna Reed (Administrator), on the \"Invoices\" page. Invoice 2026/014 already exists.",
        "Click \"Edit\" on the Sunrise Bakery draft. At the bottom of the page there is the \"Issue the invoice\" box, with the first free number already filled in.",
        "Type 14 as the number, that is, a number already in use, and press \"Issue\".",
        "An error dialog opens above the form, with the red icon: read the message.",
    ];

    public override ManualTrial Trial => new(
        Username: "anna",
        StartPath: "/invoices",
        Vulnerable: new TrialInstructions(
            Steps,
            Expected: "The error dialog shows the technical text of the exception in red: `SqliteException`, \"UNIQUE constraint failed\", the name of the `Invoice` table and of its columns, the server's file paths. That is how an attacker learns what the database looks like.",
            Proves: "The technical error message, meant for the developer, is shown as is to whoever uses the program.",
            Breakpoint: new BreakpointHint(
                File: "Chapters/Ch13.ErrorHandling/Vulnerable/ErrorHandlingApi.cs",
                Line: "on the `string errorDetails = ex.ToString();` line, in the `error-details-vulnerable` region",
                Watch:
                [
                    "`errorDetails` contains the full text of the database exception (table, columns, lines of code): it is what ends up in the error dialog.",
                ])),
        Secure: new TrialInstructions(
            Steps,
            Expected: "The error dialog only says \"The operation failed. Support reference: ...\", with a short code. The technical detail is not there: it went only to the internal log (the \"Log\" page).",
            Proves: "The user gets a generic message with a reference; the technical detail stays on the server, in the log, for whoever needs to investigate.",
            Breakpoint: new BreakpointHint(
                File: "Chapters/Ch13.ErrorHandling/Secure/ErrorHandlingApi.cs",
                Line: "on the `logger.LogWarning(ex, ...)` line, in the `error-details-secure` region",
                Watch:
                [
                    "The exception detail goes to `logger` (the log), while the user gets only `message`, with no details.",
                ])));

    public override Task RunAsync(CodeVariant variant, AttackRun run, LabContext context, CancellationToken ct)
    {
        run.Failed("This case is tried by hand: follow the steps on the chapter page.");
        return Task.CompletedTask;
    }
}
