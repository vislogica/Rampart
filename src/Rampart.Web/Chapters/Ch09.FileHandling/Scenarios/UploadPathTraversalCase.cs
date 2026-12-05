using Rampart.Web.Lab;

namespace Rampart.Web.Chapters.Ch09.Scenarios;

// Case 9.1: a file uploaded with a name that climbs up a folder ends up outside the documents
// folder. The secure version saves with a name chosen by the server and checks the path.
// It is tried from the attach form: the operating system picks the file name and it cannot
// contain "/", but the "Document name" field accepts any text.
public sealed class UploadPathTraversalCase : Ch09Case
{
    public override string Slug => "upload-path-traversal";
    public override string Title => "Path traversal on upload";
    public override string Summary =>
        "From an order's detail you attach a file and in the \"Document name\" field you type a name that climbs up a folder: in the vulnerable version the file ends up outside the documents folder.";
    public override string BookReference => "chapter 9, case 9.1";
    public override CodeLocation VulnerableCode => new("Ch09.FileHandling/Vulnerable/UnsafeDocumentIO.cs", "save-file-vulnerable");
    public override CodeLocation SecureCode => new("Ch09.FileHandling/Secure/DocumentApi.cs", "save-file-secure");

    private static readonly IReadOnlyList<string> Steps =
    [
        "After signing in you are in the detail of order ORD-2026-0105 (`/orders/5`). At the bottom of the page there are \"Attached documents\" and the form to attach a document.",
        "First a normal upload: choose any PDF or image from your computer, leave \"Document name\" empty and press \"Attach\". The green message says where the server saved the file.",
        "Now a name that climbs up a folder: choose a file again, type `../outside-documents.pdf` in the \"Document name\" field and press \"Attach\". Look again at where the file ended up.",
    ];

    public override ManualTrial Trial => new(
        Username: "mark",
        StartPath: "/orders/5",
        Vulnerable: new TrialInstructions(
            Steps,
            Expected: "The first file ends up inside `...\\App_Data\\documents\\`. The second, with `..` in the name, ends up in `...\\App_Data\\outside-documents.pdf`: one level outside the documents folder.",
            Proves: "The name chosen by the uploader decides where the file is written: with the right name the file escapes the folder and can overwrite a server file.",
            Breakpoint: new BreakpointHint(
                File: "Chapters/Ch09.FileHandling/Vulnerable/UnsafeDocumentIO.cs",
                Line: "on the `string path = Path.Combine(store.Root, fileName);` line, in the `save-file-vulnerable` region",
                Watch:
                [
                    "`fileName` is `../outside-documents.pdf`: it is what you typed in the \"Document name\" field, with `..` inside.",
                    "`path` points one level above `store.Root`: the path has already left the documents folder.",
                ])),
        Secure: new TrialInstructions(
            Steps,
            Expected: "Both files end up inside `...\\App_Data\\documents\\`, with a random name (a GUID): the name `../outside-documents.pdf` was ignored.",
            Proves: "The server decides the name the file is saved with. The user's name is used only as a label in the database, not to write to disk.",
            Breakpoint: new BreakpointHint(
                File: "Chapters/Ch09.FileHandling/Secure/DocumentApi.cs",
                Line: "on the `string storedName = $\"{Guid.NewGuid():N}{extension}\";` line, in the `save-file-secure` region",
                Watch:
                [
                    "`storedName` is a GUID with the extension: it contains nothing of what the user typed.",
                    "`fullPath` goes through the `PathFor` check and stays inside the documents folder.",
                ])));

    public override Task RunAsync(CodeVariant variant, AttackRun run, LabContext context, CancellationToken ct)
    {
        run.Failed("This case is tried by hand: follow the steps on the chapter page.");
        return Task.CompletedTask;
    }
}
