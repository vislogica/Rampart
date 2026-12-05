using Rampart.Web.Lab;

namespace Rampart.Web.Chapters.Ch09.Scenarios;

// Case 9.2: asking for a document with a name that climbs up a folder makes the server read a file
// outside the documents folder. The secure version looks the document up by name among the order's
// documents and reads from the name saved by the server.
// It is tried from the address bar: the ".." after the "?" stay as they are; in the path, the browser would remove them.
public sealed class DownloadPathTraversalCase : Ch09Case
{
    public override string Slug => "download-path-traversal";
    public override string Title => "Path traversal on download";
    public override string Summary =>
        "From an order's detail you open a document and change the name in the address to one that climbs up a folder: in the vulnerable version you download a confidential file out of place.";
    public override string BookReference => "chapter 9, case 9.2";
    public override CodeLocation VulnerableCode => new("Ch09.FileHandling/Vulnerable/UnsafeDocumentIO.cs", "download-file-vulnerable");
    public override CodeLocation SecureCode => new("Ch09.FileHandling/Secure/DocumentApi.cs", "download-file-secure");

    private static readonly IReadOnlyList<string> Steps =
    [
        "After signing in you are in the detail of order ORD-2026-0105 (`/orders/5`). In \"Attached documents\" open \"sample-invoice.png\": the address bar shows `/orders/5/documents/content?name=sample-invoice.png`.",
        "Replace the part after `name=` with a name that climbs up to the fake confidential file the Lab put next to the documents folder. Full address: `/orders/5/documents/content?name=../fake-service-keys.txt`. Press Enter.",
        "Look at what the browser answers. Note: the `..` after the `?` stay as they are; if you put them before the `?`, in the path, the browser would remove them before sending.",
    ];

    public override ManualTrial Trial => new(
        Username: "mark",
        StartPath: "/orders/5",
        Vulnerable: new TrialInstructions(
            Steps,
            Expected: "The browser shows the content of the fake confidential file (ServiceApiKey, DbPassword), which lives outside the documents folder. In the same way you could read the server's configuration file with the real passwords.",
            Proves: "The name asked for by the user decides which file is opened: with one or more `..` a file outside the documents folder is read.",
            Breakpoint: new BreakpointHint(
                File: "Chapters/Ch09.FileHandling/Vulnerable/UnsafeDocumentIO.cs",
                Line: "on the `string path = Path.Combine(store.Root, fileName);` line, in the `download-file-vulnerable` region",
                Watch:
                [
                    "`fileName` is `../fake-service-keys.txt`: it comes from the address, with `..` inside.",
                    "`path` points one level above `store.Root`: a file outside the documents folder is about to be read.",
                ])),
        Secure: new TrialInstructions(
            Steps,
            Expected: "The browser shows \"Document not found.\": that name is not among the order's documents, so the server reads nothing from disk.",
            Proves: "The document is looked up by name among the order's documents and read from the name saved by the server (a GUID): what the user types never gets to read a file.",
            Breakpoint: new BreakpointHint(
                File: "Chapters/Ch09.FileHandling/Secure/DocumentApi.cs",
                Line: "on the `if (document is null)` line, in the `download-file-secure` region",
                Watch:
                [
                    "`document` is `null`: no document of the order is called `../fake-service-keys.txt`.",
                    "It exits with \"Document not found.\" before touching the disk. The user's name never reaches `File`.",
                ])));

    public override Task RunAsync(CodeVariant variant, AttackRun run, LabContext context, CancellationToken ct)
    {
        run.Failed("This case is tried by hand: follow the steps on the chapter page.");
        return Task.CompletedTask;
    }
}
