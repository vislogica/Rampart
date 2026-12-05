using Rampart.Web.Lab;

namespace Rampart.Web.Chapters.Ch12.Scenarios;

// Case 12.2: a reset code generated with System.Random is rebuilt by trying time-based seeds.
// It is tried from the "Users" page: a code to three users in the same instant, then the "Fake mailbox".
public sealed class PredictableTokenCase : Ch12Case
{
    public override string Slug => "predictable-token";
    public override IReadOnlyList<string> LabUsers => ["anna"];
    public override string Title => "Predictable reset code";
    public override string Summary =>
        "You send the password reset code to three users with one click and compare the emails in the fake mailbox: with System.Random (vulnerable version) the seed is the time to the second, so the three codes are identical and whoever knows the time can rebuild them.";
    public override string BookReference => "chapter 12, case 12.2";
    public override CodeLocation VulnerableCode => new("Ch12.WeakCryptography/Vulnerable/WeakToken.cs", "weak-token-vulnerable");
    public override CodeLocation SecureCode => new("Ch12.WeakCryptography/Secure/ResetToken.cs", "token-secure");

    private static readonly IReadOnlyList<string> Steps =
    [
        "After signing in you are in the business app as Anna Reed (Administrator), on the \"Users\" page.",
        "Check three users, for example `mark`, `lumen` and `greenfield`, and press \"Send the reset code to the selected users\". That is what an administrator does when asking everyone to change their password.",
        "Open \"Fake mailbox\" in the menu: there are three emails, one per user. Open the emails and compare the three codes.",
    ];

    public override ManualTrial Trial => new(
        Username: "anna",
        StartPath: "/users",
        Vulnerable: new TrialInstructions(
            Steps,
            Expected: "The three codes are identical (eight digits, for example `62422782`): three different users, in the same second, receive the same code. Each of the three knows the other two's codes.",
            Proves: "The code is computed by System.Random with the seed equal to the time to the second: whoever knows roughly when you asked for the reset repeats the same computation for the nearby seconds and finds your code.",
            Breakpoint: new BreakpointHint(
                File: "Chapters/Ch12.WeakCryptography/Vulnerable/WeakToken.cs",
                Line: "on the `Random random = new Random(seed);` line, in the `weak-token-vulnerable` region",
                Watch:
                [
                    "`seed` is the time in seconds: with the same second, `new Random(seed)` gives the same sequence and therefore the same code.",
                ])),
        Secure: new TrialInstructions(
            Steps,
            Expected: "The three codes are long and completely different: there is no seed to guess, the possible codes are 2^256.",
            Proves: "RandomNumberGenerator takes its randomness from the operating system: two calls always give different results, impossible to rebuild from the time or from anything else.",
            Breakpoint: new BreakpointHint(
                File: "Chapters/Ch12.WeakCryptography/Secure/ResetToken.cs",
                Line: "on the `byte[] randomBytes = RandomNumberGenerator.GetBytes(TokenBytes);` line, in the `token-secure` region",
                Watch:
                [
                    "`randomBytes` is different on every call and depends on no seed: the computation cannot be repeated.",
                ])));

    public override Task RunAsync(CodeVariant variant, AttackRun run, LabContext context, CancellationToken ct)
    {
        run.Failed("This case is tried by hand: follow the steps on the chapter page.");
        return Task.CompletedTask;
    }
}
