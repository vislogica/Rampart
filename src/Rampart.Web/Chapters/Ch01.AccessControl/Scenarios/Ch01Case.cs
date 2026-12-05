using Rampart.Web.Lab;

namespace Rampart.Web.Chapters.Ch01.Scenarios;

// Common base of the two chapter 1 cases.
public abstract class Ch01Case : LabCaseBase
{
    public override int Chapter => 1;
    public override string Owasp => "OWASP A01:2025 Broken Access Control";
    public override string Iso27001 => "5.15, 8.3";
    public override string TestClass => "tests/Rampart.Tests/Ch01/Ch01AccessControlTests.cs";

    // Chapter 1 cases are tried only by hand (see Trial): there is no automatic trial.
    public override Task RunAsync(CodeVariant variant, AttackRun run, LabContext context, CancellationToken ct)
    {
        run.Failed("This case is tried by hand: follow the steps on the chapter page.");
        return Task.CompletedTask;
    }
}
