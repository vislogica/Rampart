using Rampart.Web.Lab;

namespace Rampart.Web.Chapters.Ch04.Scenarios;

// Common base of the two chapter 4 cases.
public abstract class Ch04Case : LabCaseBase
{
    public override int Chapter => 4;
    public override string Owasp => "OWASP A02:2025 Security Misconfiguration";
    public override string Iso27001 => "8.9, 8.26";
    public override string TestClass => "tests/Rampart.Tests/Ch04/Ch04SecurityHeadersTests.cs";
}
