using Rampart.Web.Lab;

namespace Rampart.Web.Chapters.Ch10.Scenarios;

// Case 10.1: a small file declares huge dimensions and makes the server allocate a lot of memory.
// It is tried from the "Documents" page: you upload a 24-byte PNG header that declares 5000 × 5000 pixels.
public sealed class HugeImageCase : Ch10Case
{
    public override string Slug => "huge-image";
    public override string Title => "Image with huge dimensions";
    public override string Summary =>
        "On the \"Documents\" page you upload a 24-byte image file that declares 5000 × 5000 pixels: in the vulnerable version the server allocates tens of MB from a few bytes of input.";
    public override string BookReference => "chapter 10, case 10.1";
    public override CodeLocation VulnerableCode => new("Ch10.ResourceConsumption/Vulnerable/UnboundedImage.cs", "image-vulnerable");
    public override CodeLocation SecureCode => new("Ch10.ResourceConsumption/Secure/ImageSizeGuard.cs", "image-limit-secure");

    private static readonly IReadOnlyList<string> Steps =
    [
        "After signing in you are in the business app as Mark Bishop (Operator), on the \"Documents\" page.",
        "Download the test file: type `/lab/file/huge-image.png` in the address bar, after the site name, and press Enter. The browser saves `huge-image.png`: 24 bytes in all.",
        "Go back to \"Documents\". In the \"Check an image\" box choose the file you just downloaded and press \"Check the image\".",
        "Read the message: how many bytes the file takes up, how many pixels it declares and how much memory the server set aside.",
    ];

    public override ManualTrial Trial => new(
        Username: "mark",
        StartPath: "/documents",
        Vulnerable: new TrialInstructions(
            Steps,
            Expected: "The orange message says \"Preview ready\": the file is 24 bytes but declares 5000 × 5000 pixels, and the server set aside about 95 MB of memory.",
            Proves: "The server trusts the dimensions declared in the file and allocates the matching memory. A few such images together exhaust the memory.",
            Breakpoint: new BreakpointHint(
                File: "Chapters/Ch10.ResourceConsumption/Vulnerable/UnboundedImage.cs",
                Line: "on the `byte[] bitmap = new byte[bytes];` line, in the `image-vulnerable` region",
                Watch:
                [
                    "`bytes` is about 100 million (5000 × 5000 × 4): it is the memory about to be allocated from 24 bytes of input.",
                ])),
        Secure: new TrialInstructions(
            Steps,
            Expected: "The red message says \"Image rejected\": it declares 5000 × 5000 pixels, over the limit, and the server set aside no memory.",
            Proves: "The secure version reads the declared dimensions from the header and compares them with a limit, without ever loading the image.",
            Breakpoint: new BreakpointHint(
                File: "Chapters/Ch10.ResourceConsumption/Secure/ImageSizeGuard.cs",
                Line: "on the `bool sizeIsValid = ...` line, in the `image-limit-secure` region",
                Watch:
                [
                    "`width` and `height` are 5000, over the 4000 limit: `sizeIsValid` is false and it is rejected before allocating.",
                ])));

    public override Task RunAsync(CodeVariant variant, AttackRun run, LabContext context, CancellationToken ct)
    {
        run.Failed("This case is tried by hand: follow the steps on the chapter page.");
        return Task.CompletedTask;
    }
}
