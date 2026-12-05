using Rampart.Web.Chapters.Ch10.Secure;
using Rampart.Web.Lab;

namespace Rampart.Web.Chapters.Ch10.Scenarios;

// Case 10.3: an export with no limits builds the whole archive in memory.
// It is tried from the "Orders" page: you ask from the address bar for an export with more items than the limit.
public sealed class UnboundedExportCase : Ch10Case
{
    public override string Slug => "unbounded-export";
    public override string Title => "Export with no limits";
    public override string Summary =>
        "From the \"Orders\" page you ask for an export with more items than the limit, changing the number in the address bar: the vulnerable version builds the whole archive in memory, the secure one stops.";
    public override string BookReference => "chapter 10, case 10.3";
    public override CodeLocation VulnerableCode => new("Ch10.ResourceConsumption/Vulnerable/UnboundedExport.cs", "export-vulnerable");
    public override CodeLocation SecureCode => new("Ch10.ResourceConsumption/Secure/StreamingZipExport.cs", "export-secure");

    private static readonly int Requested = StreamingZipExport.MaxEntries + 1;   // over the limit

    private static readonly IReadOnlyList<string> Steps =
    [
        "After signing in you are in the business app as Mark Bishop (Operator), on the \"Orders\" page.",
        "Below the list, in the \"Export to ZIP\" box, leave 100 and press \"Export\": the message says how large the archive is.",
        "Try typing 10001 in the field: the browser does not accept it, the maximum is 10000. But look at the address bar: it ends with `/orders/export?count=100`.",
        "In the address bar type `/orders/export?count=" + Requested + "`, one over the limit, and press Enter.",
    ];

    public override ManualTrial Trial => new(
        Username: "mark",
        StartPath: "/orders",
        Vulnerable: new TrialInstructions(
            Steps,
            Expected: "The orange message says \"Archive ready: " + Requested + " documents\" with the KB built in memory: the server built the whole archive in RAM, over the limit.",
            Proves: "No limit on the number of items: the whole archive sits in memory. With bigger items, or many exports together, the server runs out of memory.",
            Breakpoint: new BreakpointHint(
                File: "Chapters/Ch10.ResourceConsumption/Vulnerable/UnboundedExport.cs",
                Line: "on the `using MemoryStream memory = new MemoryStream();` line, in the `export-vulnerable` region",
                Watch:
                [
                    "The archive is built inside a `MemoryStream`: it grows in RAM with every item, with no ceiling.",
                ])),
        Secure: new TrialInstructions(
            Steps,
            Expected: "The red message says \"Export of " + Requested + " documents rejected: Export too large: over 10000 items.\".",
            Proves: "The secure version writes the archive directly to the output stream, one item at a time, and stops once the maximum number is exceeded.",
            Breakpoint: new BreakpointHint(
                File: "Chapters/Ch10.ResourceConsumption/Secure/StreamingZipExport.cs",
                Line: "on the `throw new InvalidOperationException(...)` line, in the `export-secure` region",
                Watch:
                [
                    "`count` went over `MaxEntries` (10000): the exception is thrown and the export stops without building everything.",
                ])));

    public override Task RunAsync(CodeVariant variant, AttackRun run, LabContext context, CancellationToken ct)
    {
        run.Failed("This case is tried by hand: follow the steps on the chapter page.");
        return Task.CompletedTask;
    }
}
