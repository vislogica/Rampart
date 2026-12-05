using Rampart.Web.Infrastructure;
using Rampart.Web.Lab;

namespace Rampart.Web.Chapters.Ch14.Scenarios;

// Common base of the two chapter 14 cases.
public abstract class Ch14Case : LabCaseBase
{
    public override int Chapter => 14;
    public override string Owasp => "OWASP A09:2025 Security Logging and Alerting Failures";
    public override string Iso27001 => "8.15, 8.16";
    public override string TestClass => "tests/Rampart.Tests/Ch14/Ch14LoggingTests.cs";

    // Reads the lines of the in-memory log, to see what was (or was not) written.
    protected static IReadOnlyList<LogRecord> ReadLog(LabContext context) =>
        context.Services.GetRequiredService<InMemoryLogStore>().Snapshot();
}
