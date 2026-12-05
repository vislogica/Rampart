using Rampart.Web.Lab;

namespace Rampart.Web.Chapters.Ch08.Scenarios;

// Case 8.2: a portal customer adds a line to the order, choosing the price themselves.
public sealed class ClientPriceCase : Ch08Case
{
    public override string Slug => "client-price";
    public override string Title => "Price chosen by the customer";
    public override string Summary =>
        "You sign in to the portal as the customer Lumen Optics. You add 50 toners from the catalog to your order, and on the confirmation page you change the price written in the address: 1 cent each.";
    public override string BookReference => "chapter 8, case 8.2";
    public override CodeLocation VulnerableCode => new("Ch08.MassAssignment/Vulnerable/OrderLineApi.cs", "order-line-vulnerable");
    public override CodeLocation SecureCode => new("Ch08.MassAssignment/Secure/OrderLineApi.cs", "order-line-secure");

    private static readonly IReadOnlyList<string> Steps =
    [
        "After signing in you are in the portal as Lumen Optics (customer), in your order ORD-2026-0105, a draft. Note the lines and the total.",
        "Open \"Catalog\" in the menu. In the toner row ($64.00) type 50 in the quantity and press \"Add to order\".",
        "The confirmation page opens. Look at the address bar: it contains the order, the product, the description, the quantity and also `price=64.00`.",
        "In the address bar change `price=64.00` to `price=0.01` and press Enter: the confirmation now says $0.01 each.",
        "Press \"Confirm\": you go back to the order. Look at the new line and the total.",
    ];

    public override ManualTrial Trial => new(
        Username: "lumen",
        StartPath: "/portal/orders/5",
        Vulnerable: new TrialInstructions(
            Steps,
            Expected: "\"Item added to the order.\" appears and the order has a line of 50 toners at $0.01 each: the total goes up by 50 cents instead of $3,200.00.",
            Proves: "The server saves the line exactly as the form sent it, price included. The price list is never read.",
            Breakpoint: new BreakpointHint(
                File: "Chapters/Ch08.MassAssignment/Vulnerable/OrderLineApi.cs",
                Line: "on the `db.OrderLines.Add(line);` line, in the `order-line-vulnerable` region",
                Watch:
                [
                    "`line.UnitPrice` is 0.01: it is the price that came from the form, that is, from the address you changed, not the list price.",
                ])),
        Secure: new TrialInstructions(
            Steps,
            Expected: "\"Item added to the order.\" appears, but the line of 50 toners costs $64.00 each: the total goes up by $3,200.00. The price written in the address was ignored.",
            Proves: "In the secure version the customer chooses only product and quantity; the server takes description and price from the price list.",
            Breakpoint: new BreakpointHint(
                File: "Chapters/Ch08.MassAssignment/Secure/OrderLineApi.cs",
                Line: "on the line that builds the new `OrderLine`, in the `order-line-secure` region",
                Watch:
                [
                    "`request` has only `ProductId` and `Quantity`: the form's 0.01 price has nowhere to go.",
                    "`product.UnitPrice` is 64.00, the list price: that is what goes into the line.",
                ])));

    public override Task RunAsync(CodeVariant variant, AttackRun run, LabContext context, CancellationToken ct)
    {
        run.Failed("This case is tried by hand: follow the steps on the chapter page.");
        return Task.CompletedTask;
    }
}
