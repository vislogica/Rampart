using Rampart.Web.Lab;

namespace Rampart.Web.Chapters.Ch02.Scenarios;

// Case 2.1: in the portal order search, a crafted term gets around the query condition
// and returns the orders of every customer (SQL injection).
public sealed class SqlInjectionCase : Ch02Case
{
    public override string Slug => "sql-injection";
    public override string Title => "SQL injection in the search";
    public override string Summary =>
        "Lumen Optics searches its orders. Instead of a number it types a piece of SQL and tries to see the orders of every customer.";
    public override string BookReference => "chapter 2, case 2.1";
    public override CodeLocation VulnerableCode => new("Ch02.Injection/Vulnerable/OrderSearchReader.cs", "sql-injection-vulnerable");
    public override CodeLocation SecureCode => new("Ch02.Injection/Secure/OrderSearchReader.cs", "sql-injection-secure");

    // The steps are the same in both versions: only the server's answer changes.
    private static readonly IReadOnlyList<string> Steps =
    [
        "After signing in you are in the customer portal, on the \"My orders\" page. At the top there is the \"Search for an order by number\" box.",
        "Type `0105` and press \"Search\": only order `ORD-2026-0105` of Lumen Optics appears. The address bar ends with `/portal?search=0105`.",
        "Now type `zzz' OR '1'='1' --` in the box and press \"Search\". No order has zzz in its number.",
    ];

    public override ManualTrial Trial => new(
        Username: "lumen",
        StartPath: "/portal",
        Vulnerable: new TrialInstructions(
            Steps,
            Expected: "All the Paper & Co. orders appear, including those of Greenfield Studio, Sunrise Bakery and Northside Hardware, with their notes. Lumen Optics was searching for a number that does not exist.",
            Proves: "The text typed in the box became part of the query. The added condition, always true, also got around the customer filter: the chapter 1 check was there, but the injection bypassed it.",
            Breakpoint: new BreakpointHint(
                File: "Chapters/Ch02.Injection/Vulnerable/OrderSearchReader.cs",
                Line: "on the STEP 3 line, `IEnumerable<Order> rows = await connection.QueryAsync<Order>(sql, parameters);`",
                Watch:
                [
                    "`term` is `zzz' OR '1'='1' --`: the text typed in the box.",
                    "`sql` ends with `LIKE '%zzz' OR '1'='1' --%';`: the term got into the command.",
                    "After F10 up to STEP 4, `orders.Count` is 6: the orders of every customer.",
                ])),
        Secure: new TrialInstructions(
            Steps,
            Expected: "The message \"No orders found.\" appears. The term was searched as is, quotes included, and no order number contains it.",
            Proves: "With the parameter, the database receives the query text and the value to search for separately. What the customer types stays data and cannot change the command.",
            Breakpoint: new BreakpointHint(
                File: "Chapters/Ch02.Injection/Secure/OrderSearchReader.cs",
                Line: "on the STEP 4 line, `IEnumerable<Order> rows = await connection.QueryAsync<Order>(sql, parameters);`",
                Watch:
                [
                    "`sql` does not contain the term: it ends with `LIKE @pattern;`.",
                    "`pattern` is `%zzz' OR '1'='1' --%`: the text typed in the box travels separately.",
                    "After F10 up to STEP 5, `orders.Count` is 0.",
                ])));
}
