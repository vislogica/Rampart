using Rampart.Web.Lab;

namespace Rampart.Web.Chapters.Ch01.Scenarios;

// Case 1.1: a customer reads another customer's order by changing the number in the address (IDOR).
public sealed class IdorCase : Ch01Case
{
    public override string Slug => "idor";
    public override string Title => "Another customer's order";
    public override string Summary =>
        "Lumen Optics opens one of its orders in the portal, changes the number in the address bar and tries to read one of Greenfield Studio's orders.";
    public override string BookReference => "chapter 1, case 1.1";
    public override CodeLocation VulnerableCode => new("Ch01.AccessControl/Vulnerable/OrderDetailReader.cs", "idor-vulnerable");
    public override CodeLocation SecureCode => new("Ch01.AccessControl/Secure/OrderDetailReader.cs", "idor-secure");

    // The steps are the same in both versions: only the server's answer changes.
    private static readonly IReadOnlyList<string> Steps =
    [
        "After signing in you are in the customer portal, on the \"My orders\" page. There are the two Lumen Optics orders: `ORD-2026-0102` and `ORD-2026-0105`.",
        "Click the number `ORD-2026-0102`: the order detail opens. Look at the address bar: it ends with `/portal/orders/2`. The 2 is the number the database uses to identify the order.",
        "In the address bar replace the final `2` with `1`, so the address ends with `/portal/orders/1`, and press Enter. Order 1 belongs to another customer, Greenfield Studio.",
    ];

    public override ManualTrial Trial => new(
        Username: "lumen",
        StartPath: "/portal",
        Vulnerable: new TrialInstructions(
            Steps,
            Expected: "Greenfield Studio's order `ORD-2026-0101` opens, with its lines and total. It is not a Lumen Optics order.",
            Proves: "The code has a vulnerability: it reads the order by number only and does not check which customer it belongs to. Changing a number in the address is enough to read another customer's data.",
            Breakpoint: new BreakpointHint(
                File: "Chapters/Ch01.AccessControl/Vulnerable/OrderDetailReader.cs",
                Line: "on the STEP 1 line, `OrderDetail? order = await Ch01Shared.OrderByIdAsync(factory, orderId);`",
                Watch:
                [
                    "`orderId` is 1: the number you typed in the address bar.",
                    "`user` is Lumen Optics, but no line uses it.",
                    "After F10, `order.CustomerName` is \"Greenfield Studio\": the server read another customer's order.",
                ])),
        Secure: new TrialInstructions(
            Steps,
            Expected: "The message \"Order not found\" appears. Order 1 exists, but it does not belong to Lumen Optics: the server answers as if it did not exist.",
            Proves: "The secure code prevents seeing another customer's order: the server ties the order to the signed-in customer, whatever number is typed in the address.",
            Breakpoint: new BreakpointHint(
                File: "Chapters/Ch01.AccessControl/Secure/OrderDetailReader.cs",
                Line: "on the STEP 1 line, `int? customerId = user.GetCustomerId();`",
                Watch:
                [
                    "`orderId` is 1: the number you typed in the address bar.",
                    "After F10, `customerId` is 2: it is Lumen Optics, read from the signed-in user and not from the address.",
                    "At STEP 3 `order` stays null: order 1 does not belong to customer 2.",
                ])));
}
