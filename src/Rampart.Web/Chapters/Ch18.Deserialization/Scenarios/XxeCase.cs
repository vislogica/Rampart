using Rampart.Web.Lab;

namespace Rampart.Web.Chapters.Ch18.Scenarios;

// Case 18.1: an XML file carries a DTD with an external entity pointing to a server file.
// The vulnerable version resolves it and the file's content ends up in the imported customer's name.
public sealed class XxeCase : Ch18Case
{
    public override string Slug => "xxe";
    public override IReadOnlyList<string> LabUsers => ["anna"];
    public override string Title => "XML that brings its own definition";
    public override string Summary =>
        "Anna imports a customer from an XML file that, instead of the name, contains a reference to a server file: the vulnerable version opens it and the confidential content ends up in the customer list.";
    public override string BookReference => "chapter 18, case 18.1";
    public override CodeLocation VulnerableCode => new("Ch18.Deserialization/Vulnerable/UnsafeXmlImport.cs", "xml-vulnerable");
    public override CodeLocation SecureCode => new("Ch18.Deserialization/Secure/SafeXmlImport.cs", "xml-secure");

    private static readonly IReadOnlyList<string> Steps =
    [
        "After signing in you are in the business app as Anna Reed, on the \"Customers\" page. At the bottom there is the \"Import a customer from XML\" box.",
        "Download the test file: in the address bar, after the site name, type `/lab/file/customer.xml` and press Enter. The browser saves `customer.xml`.",
        "Open it with Notepad. The customer's name is not there: in its place there is `&secret;`, an entity defined at the top of the file that points to a server file (`fake-service-keys.txt`, a fake confidential file of the Lab).",
        "Go back to \"Customers\", choose `customer.xml` in the import box and press \"Import\".",
    ];

    public override ManualTrial Trial => new(
        Username: "anna",
        StartPath: "/customers",
        Vulnerable: new TrialInstructions(
            Steps,
            Expected: "\"Customer imported\" appears and the list has a customer whose company name is the content of the server's confidential file: \"FAKE-SECRET... ServiceApiKey=... DbPassword=...\".",
            Proves: "The permissive reader processes the DTD and opens the file named by the XML: whoever prepares the file decides which server file to read.",
            Breakpoint: new BreakpointHint(
                File: "Chapters/Ch18.Deserialization/Vulnerable/UnsafeXmlImport.cs",
                Line: "on the `string name = nameNode.InnerText;` line, in the `xml-vulnerable` region",
                Watch:
                [
                    "`nameNode.InnerText` contains the text of the server file: the `&secret;` entity was replaced with the file's content.",
                ])),
        Secure: new TrialInstructions(
            Steps,
            Expected: "The red message \"The file contains a DTD: for security reasons it is not read.\" appears and no customer is added.",
            Proves: "With the DTD prohibited and no resolver, an XML file cannot make the server open files or addresses.",
            Breakpoint: new BreakpointHint(
                File: "Chapters/Ch18.Deserialization/Secure/SafeXmlImport.cs",
                Line: "on the `document.Load(reader);` line, in the `xml-secure` region",
                Watch:
                [
                    "When you press F10, the line throws an `XmlException`: the DTD is prohibited and reading stops before opening any file.",
                ])));

    public override Task RunAsync(CodeVariant variant, AttackRun run, LabContext context, CancellationToken ct)
    {
        run.Failed("This case is tried by hand: follow the steps on the chapter page.");
        return Task.CompletedTask;
    }
}
