using Rampart.Web.Lab;

namespace Rampart.Web.Chapters.Ch14.Scenarios;

// Case 14.2: a sensitive operation (deactivating a user) leaves no trace in the log.
// It is tried with the real Users page: you press "Deactivate" and look at the Log.
public sealed class MissingAuditCase : Ch14Case
{
    public override string Slug => "missing-audit";
    public override IReadOnlyList<string> LabUsers => ["anna"];
    public override string Title => "Untracked sensitive action";
    public override string Summary =>
        "From the Users page you deactivate a user with the \"Deactivate\" button. The vulnerable version writes nothing in the log: afterwards, nobody can know who did it.";
    public override string BookReference => "chapter 14, case 14.2";
    public override CodeLocation VulnerableCode => new("Ch14.Logging/Vulnerable/LoggingApi.cs", "missing-audit-vulnerable");
    public override CodeLocation SecureCode => new("Ch14.Logging/Secure/LoggingApi.cs", "missing-audit-secure");

    private static readonly IReadOnlyList<string> Steps =
    [
        "After signing in you are on the \"Users\" page (`/users`) as Anna Reed (Administrator).",
        "Find Lumen Optics in the list and press \"Deactivate\".",
        "Open the \"Log\" page (Tools menu › \"Log\") and look for a trace of the operation.",
    ];

    public override ManualTrial Trial => new(
        Username: "anna",
        StartPath: "/users",
        Vulnerable: new TrialInstructions(
            Steps,
            Expected: "Lumen Optics is deactivated, but the log has no line about the operation: after an incident it is impossible to know who deactivated whom, and when.",
            Proves: "The sensitive operation runs without leaving a trace: without an audit entry, there is no way to rebuild what happened.",
            Breakpoint: new BreakpointHint(
                File: "Chapters/Ch14.Logging/Vulnerable/LoggingApi.cs",
                Line: "inside `LogDeactivation`, in the `missing-audit-vulnerable` region",
                Watch:
                [
                    "The method is empty: there is no call to `logger`, so the deactivation leaves no trace.",
                ])),
        Secure: new TrialInstructions(
            Steps,
            Expected: "The log shows the line \"AUDIT: user Anna Reed deactivated the user with id 4.\", with the time: who acted, on whom, when.",
            Proves: "Every sensitive operation leaves an audit entry, which lets you rebuild what happened.",
            Breakpoint: new BreakpointHint(
                File: "Chapters/Ch14.Logging/Secure/LoggingApi.cs",
                Line: "on the `logger.LogInformation(\"AUDIT: ...\", actorName, userId);` line, in the `missing-audit-secure` region",
                Watch:
                [
                    "`actorName` is \"Anna Reed\" and `userId` is 4: the audit entry says who acted and on whom.",
                ])));

    public override Task RunAsync(CodeVariant variant, AttackRun run, LabContext context, CancellationToken ct)
    {
        run.Failed("This case is tried by hand: follow the steps on the chapter page.");
        return Task.CompletedTask;
    }
}
