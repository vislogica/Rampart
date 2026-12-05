using Rampart.Web.Lab;

namespace Rampart.Web.Chapters.Ch03.Scenarios;

// Common base of the two chapter 3 cases.
public abstract class Ch03Case : LabCaseBase
{
    public override int Chapter => 3;
    public override string Owasp => "OWASP A07:2025 Authentication Failures";
    public override string Iso27001 => "8.5, 5.17";
    public override string TestClass => "tests/Rampart.Tests/Ch03/Ch03AuthenticationTests.cs";

    // Chapter 3 cases are tried only by hand (see Trial): there is no automatic trial.
    public override Task RunAsync(CodeVariant variant, AttackRun run, LabContext context, CancellationToken ct)
    {
        run.Failed("This case is tried by hand: follow the steps on the chapter page.");
        return Task.CompletedTask;
    }
}
