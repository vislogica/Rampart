using Rampart.Web.Lab;

namespace Rampart.Web.Chapters.Ch02.Scenarios;

// Common base of the two chapter 2 cases.
public abstract class Ch02Case : LabCaseBase
{
    public override int Chapter => 2;
    public override string Owasp => "OWASP A05:2025 Injection";
    public override string Iso27001 => "8.26, 8.28";
    public override string TestClass => "tests/Rampart.Tests/Ch02/Ch02InjectionTests.cs";

    // Chapter 2 cases are tried only by hand (see Trial): there is no automatic trial.
    public override Task RunAsync(CodeVariant variant, AttackRun run, LabContext context, CancellationToken ct)
    {
        run.Failed("This case is tried by hand: follow the steps on the chapter page.");
        return Task.CompletedTask;
    }
}
