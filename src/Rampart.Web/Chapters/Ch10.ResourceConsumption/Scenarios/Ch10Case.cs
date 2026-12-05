using Rampart.Web.Lab;

namespace Rampart.Web.Chapters.Ch10.Scenarios;

// Common base of the three chapter 10 cases.
public abstract class Ch10Case : LabCaseBase
{
    public override int Chapter => 10;
    public override string Owasp => "OWASP A06:2025 Insecure Design · API4:2023 Unrestricted Resource Consumption";
    public override string Iso27001 => "8.6, 8.26";
    public override string TestClass => "tests/Rampart.Tests/Ch10/Ch10ResourceConsumptionTests.cs";
}
