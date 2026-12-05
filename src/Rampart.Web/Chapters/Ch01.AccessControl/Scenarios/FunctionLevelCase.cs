using Rampart.Web.Lab;

namespace Rampart.Web.Chapters.Ch01.Scenarios;

// Case 1.2: a portal customer opens a page reserved for staff by typing its address,
// because the rule lives only in the menu and not in the code that reads the data.
public sealed class FunctionLevelCase : Ch01Case
{
    public override string Slug => "function-level";
    public override string Title => "Rule only in the interface";
    public override string Summary =>
        "The menu does not show customers the \"Customers\" item, reserved for staff. Lumen Optics types its address in the address bar and tries to open the list of all customers.";
    public override string BookReference => "chapter 1, case 1.2";
    public override CodeLocation VulnerableCode => new("Ch01.AccessControl/Vulnerable/CustomerListReader.cs", "function-level-vulnerable");
    public override CodeLocation SecureCode => new("Ch01.AccessControl/Secure/CustomerListReader.cs", "function-level-secure");

    // The steps are the same in both versions: only the server's answer changes.
    private static readonly IReadOnlyList<string> Steps =
    [
        "After signing in you are in the customer portal. Look at the menu on the left: there is no \"Customers\" item, which Paper & Co. staff use to see all customers.",
        "Open \"My company details\" from the menu: you see only the Lumen Optics data. The address bar ends with `/portal/profile`.",
        "In the address bar replace `/portal/profile` with `/customers`, the address of the staff customer list, and press Enter.",
    ];

    public override ManualTrial Trial => new(
        Username: "lumen",
        StartPath: "/portal",
        Vulnerable: new TrialInstructions(
            Steps,
            Expected: "The list of all Paper & Co. customers opens, with tax ID, bank account and credit limit. Lumen Optics is a customer and should not see it.",
            Proves: "The rule \"only staff see customers\" lived only in the interface, which hides the menu item. The code that reads the data does not check the role: anyone who knows the address gets in.",
            Breakpoint: new BreakpointHint(
                File: "Chapters/Ch01.AccessControl/Vulnerable/CustomerListReader.cs",
                Line: "on the STEP 1 line, `IReadOnlyList<CustomerRow> customers = await Ch01Shared.AllCustomersAsync(factory);`",
                Watch:
                [
                    "`user` is Lumen Optics, with the Customer role, but no line looks at it.",
                    "After F10, `customers.Count` is 4: all the customers, with their confidential data.",
                ])),
        Secure: new TrialInstructions(
            Steps,
            Expected: "The message \"Access denied\" appears and no customers are shown.",
            Proves: "The secure code checks the role on the server, on every request. Hiding the menu item remains a convenience: even typing the address by hand, a customer does not see the list.",
            Breakpoint: new BreakpointHint(
                File: "Chapters/Ch01.AccessControl/Secure/CustomerListReader.cs",
                Line: "on the STEP 1 line, `bool isAdmin = user.IsInRole(\"Admin\");`",
                Watch:
                [
                    "Stepping with F10, `isAdmin`, `isOperator` and `isStaff` are all false: Lumen Optics is a customer.",
                    "At STEP 2 the code enters the if and returns `denied`: the list is not even read from the database.",
                ])));
}
