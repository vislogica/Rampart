using Rampart.Web.Auth;
using Rampart.Web.Domain;
using Rampart.Web.Lab;

namespace Rampart.Web.Chapters.Ch11.Scenarios;

// Case 11.1: two customers open "My invoices" at the same moment. The service that remembers
// the signed-in customer is a singleton, so the second takes the place of the first.
public sealed class SharedSingletonCase : Ch11Case
{
    public override string Slug => "shared-singleton";
    public override IReadOnlyList<string> LabUsers => ["lumen", "greenfield"];
    public override string Title => "Another customer's invoices";
    public override string Summary =>
        "Lumen Optics and Greenfield Studio open their invoices in two browsers. When Lumen Optics presses \"Refresh\", it sees Greenfield Studio's invoices.";
    public override string BookReference => "chapter 11, case 11.1";
    public override CodeLocation VulnerableCode => new("Ch11.BlazorServer/Vulnerable/MyInvoicesService.cs", "invoices-vulnerable");
    public override CodeLocation SecureCode => new("Ch11.BlazorServer/Secure/MyInvoicesService.cs", "invoices-secure");

    private static readonly IReadOnlyList<string> Steps =
    [
        "After signing in you are in the portal as Lumen Optics, in \"My invoices\" (`/portal/invoices`). You see your invoices; the notice says the service believes the customer is Lumen Optics.",
        "Open a second, private (incognito) browser window. Go to `/lab/ch11`, case \"Another customer's invoices\", and press \"Start the trial on the vulnerable version\" again: sign in as `greenfield` (Greenfield Studio) and you land on the same page. Now the notice says the service believes the customer is Greenfield Studio.",
        "Go back to the first window (Lumen Optics) and press \"Refresh\".",
    ];

    public override ManualTrial Trial => new(
        Username: "lumen",
        StartPath: "/portal/invoices",
        Vulnerable: new TrialInstructions(
            Steps,
            Expected: "When Lumen Optics presses \"Refresh\", it sees Greenfield Studio's invoices: the last customer who opened the page in the other window.",
            Proves: "The service that remembers the customer is a singleton, that is, one for the whole application: the second user who opens the page takes the place of the first.",
            Breakpoint: new BreakpointHint(
                File: "Chapters/Ch11.BlazorServer/Vulnerable/MyInvoicesService.cs",
                Line: "on the `int? customerId = current.CustomerId;` line, in the `invoices-vulnerable` region",
                Watch:
                [
                    "`current.CustomerId` is the customer of the last window that opened the page (Greenfield Studio), not necessarily who is asking for the invoices now (Lumen Optics).",
                ])),
        Secure: new TrialInstructions(
            Steps,
            Expected: "When Lumen Optics presses \"Refresh\", it still sees only its own invoices: the second window does not change what the first one sees.",
            Proves: "The secure version does not keep the customer in the service: it asks the circuit's user every time, that is, the browser tab's. Each tab has its own.",
            Breakpoint: new BreakpointHint(
                File: "Chapters/Ch11.BlazorServer/Secure/MyInvoicesService.cs",
                Line: "on the `AuthenticationState state = await authentication.GetAuthenticationStateAsync();` line, in the `invoices-secure` region",
                Watch:
                [
                    "`state.User` is always the user of this tab: in the Lumen Optics tab it stays Lumen Optics, even after another customer has opened the page elsewhere.",
                ])));

    public override async Task RunAsync(CodeVariant variant, AttackRun run, LabContext context, CancellationToken ct)
    {
        await context.ResetDataAsync(run, ct);

        await using var lumen = await OpenCircuitAsync(context, LabUsers[0]);
        var mine = await OpenPageAsync(variant, lumen.ServiceProvider);
        run.Log($"Browser 1: Lumen Optics signs in and opens \"My invoices\". It sees {Describe(mine)}.");

        await using var greenfield = await OpenCircuitAsync(context, LabUsers[1]);
        var theirs = await OpenPageAsync(variant, greenfield.ServiceProvider);
        run.Log($"Browser 2: Greenfield Studio signs in and opens the same page. It sees {Describe(theirs)}.");

        var refreshed = await RefreshAsync(variant, lumen.ServiceProvider);
        run.Log($"Browser 1: Lumen Optics presses \"Refresh\". It sees {Describe(refreshed)}.");

        var lumenId = (await CurrentUserAsync(lumen.ServiceProvider)).GetCustomerId();
        var foreign = refreshed.Where(i => i.CustomerId != lumenId).ToList();
        if (foreign.Count > 0)
            run.Succeeded($"Lumen Optics sees {Describe(foreign)}: the service is one for the whole application " +
                          "and remembers the last customer who opened the page.");
        else
            run.Blocked("Everyone sees only their own invoices: each browser has its own service and the customer is read from the signed-in user.");
    }

    // What the page does when it opens: the vulnerable version sets the customer in the service.
    private static async Task<IReadOnlyList<Invoice>> OpenPageAsync(CodeVariant variant, IServiceProvider circuit)
    {
        if (variant == CodeVariant.Vulnerable)
            circuit.GetRequiredService<Vulnerable.PortalUserContext>().SetUser(await CurrentUserAsync(circuit));
        return await RefreshAsync(variant, circuit);
    }

    private static Task<IReadOnlyList<Invoice>> RefreshAsync(CodeVariant variant, IServiceProvider circuit) =>
        variant == CodeVariant.Vulnerable
            ? circuit.GetRequiredService<Vulnerable.MyInvoicesService>().GetAsync()
            : circuit.GetRequiredService<Secure.MyInvoicesService>().GetAsync();

    private static string Describe(IReadOnlyList<Invoice> invoices) =>
        invoices.Count == 0
            ? "no invoices"
            : string.Join(", ", invoices.Select(i => $"invoice {i.DisplayNumber} of {i.CustomerName}"));
}
