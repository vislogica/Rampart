using Rampart.Web.Lab;

namespace Rampart.Web.Chapters.Ch10.Scenarios;

// Case 10.2: a specially crafted text makes a validation done with a vulnerable regular
// expression extremely slow (ReDoS). It is tried from the "Documents" page: you check the text and watch the time.
public sealed class SlowRegexCase : Ch10Case
{
    public override string Slug => "slow-regex";
    public override string Title => "Slow regular expression";
    public override string Summary =>
        "On the \"Documents\" page you check a string of 26 \"a\" characters followed by an exclamation mark: in the vulnerable version the validation keeps the CPU busy for seconds (ReDoS).";
    public override string BookReference => "chapter 10, case 10.2";
    public override CodeLocation VulnerableCode => new("Ch10.ResourceConsumption/Vulnerable/SlowRegex.cs", "regex-vulnerable");
    public override CodeLocation SecureCode => new("Ch10.ResourceConsumption/Secure/SafeTextValidator.cs", "validation-secure");

    // Many 'a's followed by a character that does not match: it makes the backtracking explode.
    public static readonly string Payload = new string('a', 26) + "!";

    private static readonly IReadOnlyList<string> Steps =
    [
        "After signing in you are in the business app as Mark Bishop (Operator), on the \"Documents\" page.",
        "In the \"Check text\" box type `aaaa` and press \"Check the text\": the answer comes at once, valid.",
        "Now type 26 \"a\" characters followed by an exclamation mark, that is, `aaaaaaaaaaaaaaaaaaaaaaaaaa!`, and press \"Check the text\" again. Count how long you wait.",
    ];

    public override ManualTrial Trial => new(
        Username: "mark",
        StartPath: "/documents",
        Vulnerable: new TrialInstructions(
            Steps,
            Expected: "The page freezes for several seconds, then the message says \"checked in\" a few thousand ms: not valid. The `^(a+)+$` match tried about 33 million ways of splitting the 26 characters before giving up.",
            Proves: "A 27-character string kept the server CPU busy for seconds. A few such requests are enough to block the service.",
            Breakpoint: new BreakpointHint(
                File: "Chapters/Ch10.ResourceConsumption/Vulnerable/SlowRegex.cs",
                Line: "on the `bool matches = Pattern.IsMatch(input);` line, in the `regex-vulnerable` region",
                Watch:
                [
                    "The breakpoint is hit, but the next line comes only after seconds: this line is what keeps the CPU busy.",
                ])),
        Secure: new TrialInstructions(
            Steps,
            Expected: "The answer comes at once: the red message says \"Text rejected after\" about 100 ms. The time limit interrupted the match and the text was rejected.",
            Proves: "The same expression, with a length limit and a 100 ms timeout, cannot be blocked: whoever crafts the text on purpose does not keep the server busy.",
            Breakpoint: new BreakpointHint(
                File: "Chapters/Ch10.ResourceConsumption/Secure/SafeTextValidator.cs",
                Line: "on the `catch (RegexMatchTimeoutException)` line, in the `validation-secure` region",
                Watch:
                [
                    "After 100 ms .NET throws `RegexMatchTimeoutException`: the `catch` runs and the validation returns `TimedOut`.",
                ])));

    public override Task RunAsync(CodeVariant variant, AttackRun run, LabContext context, CancellationToken ct)
    {
        run.Failed("This case is tried by hand: follow the steps on the chapter page.");
        return Task.CompletedTask;
    }
}
