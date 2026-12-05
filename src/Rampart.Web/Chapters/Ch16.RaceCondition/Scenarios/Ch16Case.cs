using Rampart.Web.Lab;

namespace Rampart.Web.Chapters.Ch16.Scenarios;

// Base comune dei due casi del capitolo 16.
public abstract class Ch16Case : LabCaseBase
{
    public override int Chapter => 16;
    public override string Owasp => "OWASP A06:2025 Insecure Design (TOCTOU, race condition)";
    public override string Iso27001 => "8.26";
    public override string TestClass => "tests/Rampart.Tests/Ch16/Ch16RaceConditionTests.cs";
}
