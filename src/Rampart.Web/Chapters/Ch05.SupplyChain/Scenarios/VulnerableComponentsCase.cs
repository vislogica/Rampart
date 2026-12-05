using Rampart.Web.Lab;

namespace Rampart.Web.Chapters.Ch05.Scenarios;

// Case 5.1: components with known vulnerabilities. By its nature it is not an attack to run in the
// Lab, but a check to do with a command: here the secure version (the process) is shown.
public sealed class VulnerableComponentsCase : LabCaseBase
{
    public override int Chapter => 5;
    public override string Slug => "vulnerable-components";
    public override string Title => "Components with known vulnerabilities";
    public override string Summary =>
        "The risk is not a flaw in your code, but a package you use that has a known vulnerability. You find it with a command and you avoid it by keeping everything up to date.";
    public override string BookReference => "chapter 5";
    public override string Owasp => "OWASP A03:2025 Software Supply Chain Failures";
    public override string Iso27001 => "8.8, 5.21";
    public override string TestClass => "—";
    public override CodeLocation VulnerableCode => new("Ch05.SupplyChain/Vulnerable/NotIncludedYet.cs", "vulnerable-components-to-integrate");
    public override CodeLocation SecureCode => new("Ch05.SupplyChain/Secure/DependencyHygiene.cs", "dependency-check");

    public override bool VulnerableAvailable => false;

    public override bool IsProcess => true;

    // The check command, taken from the only true source: the constant of the secure version.
    public override string? ProcessCommand => Secure.DependencyHygiene.CheckVulnerable;

    // The trial steps, the same as in the book (chapter 5).
    public override IReadOnlyList<string> ProcessSteps =>
    [
        "Open a terminal in the project's samples/Ch05.SupplyChain folder (in Visual Studio: right-click the VulnerableSample project, then \"Open in Terminal\"). You do not need to run the project.",
        "Run the check: dotnet list package --vulnerable --include-transitive. System.Text.Encodings.Web 4.7.1 appears, with Critical severity and the link to the advisory.",
        "See which version is current: dotnet list package --outdated. The \"Latest\" column shows the newest available version.",
        "Fix it: open VulnerableSample.csproj and change Version=\"4.7.1\" to the latest version.",
        "Run the first command again: now it says the project has no vulnerable packages.",
        "Put version 4.7.1 back if you want to repeat the trial from the start.",
    ];

    public override Task RunAsync(CodeVariant variant, AttackRun run, LabContext context, CancellationToken ct)
    {
        run.Log("This chapter has no attack to run: the vulnerability lives in a package, not in the Rampart code.");
        run.Log("The check is done from the command line, in the project folder:");
        run.Log("dotnet list package --vulnerable --include-transitive");
        run.Blocked("The risk of components is handled with a periodic check and updates. " +
                    "See chapter 5 of the book; the code alongside collects the useful commands and settings.");
        return Task.CompletedTask;
    }
}
