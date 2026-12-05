using Rampart.Web.Auth;
using Rampart.Web.Data;
using Rampart.Web.Lab;

namespace Rampart.Web.Chapters.Ch11.Scenarios;

// Case 11.2: from the browser console, a customer calls the [JSInvokable] method of the quantity
// slider with values the page would never let them choose.
public sealed class JsInvokableCase : Ch11Case
{
    public override string Slug => "jsinvokable";
    public override IReadOnlyList<string> LabUsers => ["lumen"];
    public override string Title => "Method called from the console";
    public override string Summary =>
        "Lumen Optics calls the method that changes quantities from the browser console: it puts 600 chairs in another customer's order and 500 toners in its own, over the slider's maximum.";
    public override string BookReference => "chapter 11, case 11.2";
    public override CodeLocation VulnerableCode => new("Ch11.BlazorServer/Vulnerable/QuantityEditor.cs", "quantity-vulnerable");
    public override CodeLocation SecureCode => new("Ch11.BlazorServer/Secure/QuantityEditor.cs", "quantity-secure");

    private const long OwnLine = 8;       // toner in Lumen Optics' order ORD-2026-0105, a draft
    private const long ForeignLine = 9;   // chairs in Northside Hardware's order ORD-2026-0106, a draft

    private static readonly IReadOnlyList<string> Steps =
    [
        "After signing in you are in the portal as Lumen Optics, on the \"My draft orders\" page (`/portal/quantities`). The table shows the lines of your orders, with the line number and a slider from 1 to 99.",
        "First the normal use: move the slider of line 8 (toner) and let go. The quantity changes and the table reloads on its own. The slider calls the `SetQuantity` method of the object that changes the quantities: it is the same method you will use from the console.",
        "The page leaves the object that changes the quantities reachable from the console as `window.rampartCh11.editor`. Open the console (F12 › Console) and call it on a line of ANOTHER customer (line 9, chairs in Northside Hardware's order) with a quantity the slider does not allow: `window.rampartCh11.editor.invokeMethodAsync('SetQuantity', 9, 600)`",
        "Then on your line 8 (toner) with a quantity over the slider's maximum: `window.rampartCh11.editor.invokeMethodAsync('SetQuantity', 8, 500)`",
        "Press \"Reload from the database\": you see your line 8.",
        "Line 9 belongs to another customer, so your portal does not show it. To see it, from the user menu at the top right choose \"Sign in as…\" › anna (Administrator), then Orders and open ORD-2026-0106 (Northside Hardware). Do not press \"Reset data\" first, or the changes disappear.",
    ];

    public override ManualTrial Trial => new(
        Username: "lumen",
        StartPath: "/portal/quantities",
        Vulnerable: new TrialInstructions(
            Steps,
            Expected: "Your line 8 becomes 500, a quantity the slider does not allow. The call on line 9 (another customer's) gives no error: opening ORD-2026-0106 as anna, the chairs line is at 600 and the order total is $113,400.00 (instead of $1,134.00).",
            Proves: "The [JSInvokable] method trusts whatever comes from the browser: it accepts any line (even another customer's) and any quantity (even over the maximum), because the page showed only allowed values.",
            Breakpoint: new BreakpointHint(
                File: "Chapters/Ch11.BlazorServer/Vulnerable/QuantityEditor.cs",
                Line: "on the `UPDATE OrderLine` line, in the `quantity-vulnerable` region",
                Watch:
                [
                    "`lineId` and `quantity` are the ones typed in the console (9 and 600, or 8 and 500): they are not checked.",
                ])),
        Secure: new TrialInstructions(
            Steps,
            Expected: "`invokeMethodAsync` returns `false` both times and no quantity changes: line 8 stays as it was and, opening ORD-2026-0106 as anna, it is still 6 chairs (total $1,134.00).",
            Proves: "The secure version checks the quantity (from 1 to 99) and changes the line only if it belongs to a draft order of this circuit's customer, read on the server and not from the browser.",
            Breakpoint: new BreakpointHint(
                File: "Chapters/Ch11.BlazorServer/Secure/QuantityEditor.cs",
                Line: "on the `bool quantityIsValid = ...` line, in the `quantity-secure` region",
                Watch:
                [
                    "With quantity 600 or 500 `quantityIsValid` is false and false is returned at once.",
                    "With a valid quantity but another customer's line, the UPDATE changes no rows (the customer filter) and false is returned.",
                ])));

    public override async Task RunAsync(CodeVariant variant, AttackRun run, LabContext context, CancellationToken ct)
    {
        await context.ResetDataAsync(run, ct);
        var factory = context.Services.GetRequiredService<DbConnectionFactory>();
        var before = await DraftLines.ByIdAsync(factory, OwnLine, ForeignLine);
        LogLines(run, "BEFORE the attack", before);

        await using var lumen = await OpenCircuitAsync(context, LabUsers[0]);
        var user = await CurrentUserAsync(lumen.ServiceProvider);
        run.Log("Lumen Optics signs in and opens the quantities page. The page hands JavaScript the " +
                "QuantityEditor object: from here on the browser console can call its [JSInvokable] methods.");

        // The page creates the object like this (see the Quantities.razor pages of the two versions).
        Func<long, int, Task<string>> setQuantity = variant == CodeVariant.Vulnerable
            ? async (line, quantity) => { await new Vulnerable.QuantityEditor(factory).SetQuantity((int)line, quantity); return "no error"; }
            : async (line, quantity) => await new Secure.QuantityEditor(factory, user.GetCustomerId()!.Value)
                .SetQuantity((int)line, quantity) ? "true, quantity changed" : "false, request rejected";

        run.Log($"Console: SetQuantity({ForeignLine}, 600), a line of a Northside Hardware order. " +
                $"Answer: {await setQuantity(ForeignLine, 600)}.");
        run.Log($"Console: SetQuantity({OwnLine}, 500), a line of its own order, over the slider's maximum. " +
                $"Answer: {await setQuantity(OwnLine, 500)}.");

        var after = await DraftLines.ByIdAsync(factory, OwnLine, ForeignLine);
        LogLines(run, "AFTER the attack", after);

        var changed = after.Where(a => before.Single(b => b.Id == a.Id).Quantity != a.Quantity).ToList();
        if (changed.Count > 0)
            run.Succeeded("The method accepted values the page does not allow: " +
                          string.Join("; ", changed.Select(l => $"{l.CustomerName}, {l.Description}: {l.Quantity}")) + ". " +
                          "The database stays like this: press \"Reset data\" to go back to the original orders.");
        else
            run.Blocked("The method checked the received values: the quantities in the database did not change.");
    }

    private static void LogLines(AttackRun run, string when, List<DraftLine> lines) =>
        run.Log($"Lines in the database {when}: " +
                string.Join("; ", lines.Select(l => $"line {l.Id}, {l.OrderNumber} of {l.CustomerName}, {l.Description}, quantity {l.Quantity}")) + ".");
}
