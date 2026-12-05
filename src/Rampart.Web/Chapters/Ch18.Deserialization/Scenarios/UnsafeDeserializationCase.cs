using Rampart.Web.Lab;

namespace Rampart.Web.Chapters.Ch18.Scenarios;

// Case 18.2: a JSON file, instead of an order, uses the "$type" field to have a class of its
// author's choosing built. The vulnerable version does it.
public sealed class UnsafeDeserializationCase : Ch18Case
{
    public override string Slug => "unsafe-deserialization";
    public override IReadOnlyList<string> LabUsers => ["anna"];
    public override string Title => "The data chooses the type";
    public override string Summary =>
        "Anna imports an order from a JSON file that, with the $type field, asks to build a class chosen by whoever wrote it: the vulnerable version builds it, the secure one always reads an order.";
    public override string BookReference => "chapter 18, case 18.2";
    public override CodeLocation VulnerableCode => new("Ch18.Deserialization/Vulnerable/UnsafeDeserialization.cs", "deserialization-vulnerable");
    public override CodeLocation SecureCode => new("Ch18.Deserialization/Secure/SafeDeserialization.cs", "deserialization-secure");

    private static readonly IReadOnlyList<string> Steps =
    [
        "After signing in you are in the business app as Anna Reed, on the \"Orders\" page. At the bottom there is the \"Import an order from a file\" box.",
        "Download the test file: in the address bar, after the site name, type `/lab/file/order.json` and press Enter. The browser saves `order.json`.",
        "Open it with Notepad. Instead of the fields of an order there is only `$type`, with the name of a Rampart class: `DangerousType`.",
        "Go back to \"Orders\", choose `order.json` in the import box and press \"Import\".",
        "Read the box. Then open the folder shown in \"File left on the server\" with File Explorer and open `created-by-dangeroustype.txt` with Notepad.",
    ];

    public override ManualTrial Trial => new(
        Username: "anna",
        StartPath: "/orders",
        Vulnerable: new TrialInstructions(
            Steps,
            Expected: "A red message says that the server built the DangerousType class, chosen by the file, with a table: the computer name, the user the server runs as, the program folder and the path of the file left next to the database. The file really exists and contains the same information.",
            Proves: "With TypeNameHandling.All the library reads from the file which class to build, and runs its constructor. Whoever writes the file chooses the code that runs on the server.",
            Breakpoint: new BreakpointHint(
                File: "Chapters/Ch18.Deserialization/Vulnerable/DangerousType.cs",
                Line: "on the first line of the `DangerousType` constructor (`string computer = Environment.MachineName;`)",
                Watch:
                [
                    "The debugger stops here during the import: it was the JSON file that got this class built.",
                    "With F10 you watch the code read computer and user and write the file to disk: code chosen by whoever wrote the JSON, running on the server.",
                ])),
        Secure: new TrialInstructions(
            Steps,
            Expected: "The red message \"The file contains fields not expected for an order: it is not imported.\" appears and no foreign class is built.",
            Proves: "The secure version always reads into the fixed ImportedOrder type, written in the code: the $type field cannot change it, and an unexpected field gets the file rejected.",
            Breakpoint: new BreakpointHint(
                File: "Chapters/Ch18.Deserialization/Secure/SafeDeserialization.cs",
                Line: "on the `ImportedOrder? order = JsonSerializer.Deserialize<ImportedOrder>(json, Options);` line, in the `deserialization-secure` region",
                Watch:
                [
                    "When you press F10, the line throws a `JsonException` for the unexpected `$type` field; the `DangerousType` constructor is never called.",
                ])));

    public override Task RunAsync(CodeVariant variant, AttackRun run, LabContext context, CancellationToken ct)
    {
        run.Failed("This case is tried by hand: follow the steps on the chapter page.");
        return Task.CompletedTask;
    }
}
