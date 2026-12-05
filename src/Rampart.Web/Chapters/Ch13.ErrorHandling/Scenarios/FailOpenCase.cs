using Rampart.Web.Lab;

namespace Rampart.Web.Chapters.Ch13.Scenarios;

// Case 13.2: the owner check throws an exception for a user with no linked customer;
// the vulnerable version, instead of denying, lets them through (fail open). It is tried from the "Show the private note" button of the order page.
public sealed class FailOpenCase : Ch13Case
{
    public override string Slug => "fail-open";
    public override IReadOnlyList<string> LabUsers => ["mark"];
    public override string Title => "An error that opens the door";
    public override string Summary =>
        "An operator, who has no linked customer, asks for the private note of a customer's order: the owner check fails with an error and the vulnerable version grants access.";
    public override string BookReference => "chapter 13, case 13.2";
    public override CodeLocation VulnerableCode => new("Ch13.ErrorHandling/Vulnerable/ErrorHandlingApi.cs", "fail-open-vulnerable");
    public override CodeLocation SecureCode => new("Ch13.ErrorHandling/Secure/ErrorHandlingApi.cs", "fail-open-secure");

    private static readonly IReadOnlyList<string> Steps =
    [
        "After signing in you are in the business app as Mark Bishop (Operator). His profile has no linked customer: he is a Paper & Co. employee.",
        "Open \"Orders\" and then Greenfield Studio's order ORD-2026-0101.",
        "At the bottom there is \"Customer's private note\": only the customer who placed the order may read it. The button, though, is there for everyone, and the server decides who can read it. Press \"Show the private note\".",
    ];

    public override ManualTrial Trial => new(
        Username: "mark",
        StartPath: "/orders",
        Vulnerable: new TrialInstructions(
            Steps,
            Expected: "Below the button, in yellow, the private note of Greenfield Studio's order appears: Mark reads it, even though it is not his.",
            Proves: "The owner check fails with an error (Mark has no customer) and the code, instead of denying, carries on: when in doubt it grants (fail open).",
            Breakpoint: new BreakpointHint(
                File: "Chapters/Ch13.ErrorHandling/Vulnerable/ErrorHandlingApi.cs",
                Line: "on the `int customerId = int.Parse(customerIdText!);` line, in the `fail-open-vulnerable` region",
                Watch:
                [
                    "`customerIdText` is null (Mark is not a customer): `int.Parse` throws an exception.",
                    "The exception ends up in the empty `catch`, and the code still gets to return the note.",
                ])),
        Secure: new TrialInstructions(
            Steps,
            Expected: "Below the button, in red, \"Access denied\" appears: the server answered 403 and the note does not arrive.",
            Proves: "The check starts from \"not authorized\" and, if something goes wrong, stays there: when in doubt it denies (fail closed).",
            Breakpoint: new BreakpointHint(
                File: "Chapters/Ch13.ErrorHandling/Secure/ErrorHandlingApi.cs",
                Line: "on the `if (!isOwner)` line, in the `fail-open-secure` region",
                Watch:
                [
                    "`isOwner` stayed false (TryParse did not find the customer): the branch is entered and 403, access denied, is returned.",
                ])));

    public override Task RunAsync(CodeVariant variant, AttackRun run, LabContext context, CancellationToken ct)
    {
        run.Failed("This case is tried by hand: follow the steps on the chapter page.");
        return Task.CompletedTask;
    }
}
