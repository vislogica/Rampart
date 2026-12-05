using Rampart.Web.Lab;

namespace Rampart.Web.Chapters.Ch07.Scenarios;

// Common base of the four chapter 7 cases.
public abstract class Ch07Case : LabCaseBase
{
    public override int Chapter => 7;
    public override string Owasp => "OWASP A06:2025 Insecure Design";
    public override string Iso27001 => "8.26, 8.27, 8.29";
    public override string TestClass => "tests/Rampart.Tests/Ch07/Ch07BusinessLogicTests.cs";
}
