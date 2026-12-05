using Rampart.Web.Lab;

namespace Rampart.Web.Chapters.Ch14.Scenarios;

// Case 14.1: the password sent at sign-in ends up in clear text in the log. It is tried with the
// real sign-in form: the sign-in you do to start the trial is logged, and on the
// "Log" page you see the password (or not).
public sealed class SecretsInLogCase : Ch14Case
{
    public override string Slug => "secrets-in-log";
    public override IReadOnlyList<string> LabUsers => ["anna"];
    public override string Title => "Secrets in the log";
    public override string Summary =>
        "You sign in from the real sign-in form with your password: the vulnerable version writes it in clear text in the log, where anyone who reads it sees it.";
    public override string BookReference => "chapter 14, case 14.1";
    public override CodeLocation VulnerableCode => new("Ch14.Logging/Vulnerable/LoggingApi.cs", "secrets-in-logs-vulnerable");
    public override CodeLocation SecureCode => new("Ch14.Logging/Secure/LoggingApi.cs", "secrets-in-logs-secure");

    private static readonly IReadOnlyList<string> Steps =
    [
        "By pressing \"Start the trial\" you have just signed in from the real sign-in form, with the user `anna` and her password. Now you are on the \"Log\" page (`/log`).",
        "Look at the top of the log for the sign-in attempt line written by your sign-in. If it is not there, press \"Refresh\".",
    ];

    public override ManualTrial Trial => new(
        Username: "anna",
        StartPath: "/log",
        Vulnerable: new TrialInstructions(
            Steps,
            Expected: "There is the line \"Sign-in attempt: user=anna, password=…\": the password you typed to get in is in the log in clear text.",
            Proves: "The sign-in password, written into the message \"to investigate sign-ins better\", ends up in the log: anyone who reads it (a colleague, a backup, a log collection service) sees it.",
            Breakpoint: new BreakpointHint(
                File: "Chapters/Ch14.Logging/Vulnerable/LoggingApi.cs",
                Line: "on the `logger.LogInformation(\"Sign-in attempt: ... password={Password}\", ...)` line, in the `secrets-in-logs-vulnerable` region",
                Watch:
                [
                    "`password` is the password you typed at sign-in, and it is passed to the log together with the username.",
                ])),
        Secure: new TrialInstructions(
            Steps,
            Expected: "There is \"Sign-in attempt for user anna.\" and \"Request data: LoginAttemptRequest { Username = anna, Password = *** }\": the password is not there, `***` stands in its place.",
            Proves: "The useful event (who tried to sign in) is logged without ever writing the secret; if the whole request is needed, SafeLog masks the fields marked `[Sensitive]`.",
            Breakpoint: new BreakpointHint(
                File: "Chapters/Ch14.Logging/Secure/LoggingApi.cs",
                Line: "on the `string requestText = SafeLog.Describe(request);` line, in the `secrets-in-logs-secure` region",
                Watch:
                [
                    "`requestText` contains `Password = ***`: the sensitive value was replaced before writing it.",
                ])));

    public override Task RunAsync(CodeVariant variant, AttackRun run, LabContext context, CancellationToken ct)
    {
        run.Failed("This case is tried by hand: follow the steps on the chapter page.");
        return Task.CompletedTask;
    }
}
