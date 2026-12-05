using Rampart.Web.Lab;

namespace Rampart.Web.Chapters.Ch02.Scenarios;

// Case 2.2: a customer hides a command in an order note; the staff page puts it into the
// HTML without encoding it and the operator's browser runs it (XSS).
public sealed class XssCase : Ch02Case
{
    public override string Slug => "xss";
    public override string Title => "Script in the order note";
    public override string Summary =>
        "Lumen Optics writes a command for the browser in the note of an order. Then the operator Mark Bishop opens that order.";
    public override string BookReference => "chapter 2, case 2.2";
    public override CodeLocation VulnerableCode => new("Ch02.Injection/Vulnerable/OrderNoteRenderer.cs", "xss-vulnerable");
    public override CodeLocation SecureCode => new("Ch02.Injection/Secure/OrderNoteRenderer.cs", "xss-secure");

    // The steps are the same in both versions: only the server's answer changes.
    private static readonly IReadOnlyList<string> Steps =
    [
        "After signing in you are in the customer portal, on the \"My orders\" page. Click the number `ORD-2026-0105`: it is a draft, and below the order data there is the \"Note for Paper & Co.\" box.",
        "In the box type `<img src=x onerror=\"alert('XSS')\">` and press \"Save note\". In the portal the note appears as text.",
        "Now become the operator who opens the order: from the menu at the top right, under \"Sign in as…\", choose \"Mark Bishop · Operator\".",
        "In the menu on the left open \"Orders\" and click the number `ORD-2026-0105`.",
    ];

    public override ManualTrial Trial => new(
        Username: "lumen",
        StartPath: "/portal",
        Vulnerable: new TrialInstructions(
            Steps,
            Expected: "The browser opens a dialog that says \"XSS\". The command Lumen Optics hid in the note ran in Mark's browser. In the \"Notes\" row only a broken image icon is left.",
            Proves: "The staff page put the note into the HTML without encoding it. Instead of an alert, the command could make Mark's browser do anything Mark can do: read data, approve orders, send them elsewhere.",
            Breakpoint: new BreakpointHint(
                File: "Chapters/Ch02.Injection/Vulnerable/OrderNoteRenderer.cs",
                Line: "on the STEP 3 line, `MarkupString markup = new MarkupString(html);`",
                Watch:
                [
                    "`noteText` is the text written by Lumen Optics, with `<img` and `onerror`.",
                    "`html` contains the note as is, inside the `<div>`: to the browser it is a piece of the page.",
                ])),
        Secure: new TrialInstructions(
            Steps,
            Expected: "No dialog. The \"Notes\" row shows the text `<img src=x onerror=\"alert('XSS')\">`, exactly as Lumen Optics wrote it.",
            Proves: "The note was encoded before entering the HTML: to the browser it is text to show, not a command to run.",
            Breakpoint: new BreakpointHint(
                File: "Chapters/Ch02.Injection/Secure/OrderNoteRenderer.cs",
                Line: "on the STEP 3 line, `string html = $\"<div class=\\\"note\\\">{safeNoteText}</div>\";`",
                Watch:
                [
                    "`noteText` is the text written by Lumen Optics, with `<img` and `onerror`.",
                    "`safeNoteText` starts with `&lt;img`: the < and > characters became harmless.",
                ])));
}
