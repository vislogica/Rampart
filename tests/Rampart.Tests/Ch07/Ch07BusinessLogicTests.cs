using System.Net;
using System.Text.RegularExpressions;
using Rampart.Web.Chapters.Ch07.Secure;
using Rampart.Web.Data;
using Rampart.Web.Domain;
using Rampart.Web.Lab;

namespace Rampart.Tests.Ch07;

// Chapter 7 — Business logic and insecure design.
// Each test replays what the reader does in the browser: starts the trial (so the Lab knows which
// version of the code to use), signs in as the case's user, opens the real page and submits its form.
// The server answers by redirecting to the page: with "result=saved" if it accepted, with "error=" if not.
public class Ch07BusinessLogicTests
{
    #region book: abuse-case-tests
    // 7.1: the vulnerable version accepts a change to an invoice already issued; the secure one rejects it.
    [Fact]
    public async Task Issued_invoice_is_frozen_only_in_the_secure_version()
    {
        Assert.Contains("result=saved", await ChangeIssuedInvoiceLineAsync(CodeVariant.Vulnerable));
        Assert.Contains("error=", await ChangeIssuedInvoiceLineAsync(CodeVariant.Secure));
    }

    // 7.2: in the vulnerable version the new bank account also changes an invoice already issued; in the secure one it does not.
    [Fact]
    public async Task Issued_invoice_document_keeps_its_bank_account_only_in_the_secure_version()
    {
        Assert.True(await BankAccountChangesOnIssuedInvoiceAsync(CodeVariant.Vulnerable));
        Assert.False(await BankAccountChangesOnIssuedInvoiceAsync(CodeVariant.Secure));
    }

    // 7.3: the vulnerable version ships an order already canceled; the secure one rejects the transition.
    [Fact]
    public async Task Cancelled_order_cannot_be_shipped_only_in_the_secure_version()
    {
        Assert.Contains("result=saved", await ShipCancelledOrderAsync(CodeVariant.Vulnerable));
        Assert.Contains("error=", await ShipCancelledOrderAsync(CodeVariant.Secure));
    }

    // 7.4: the vulnerable version accepts a line with a negative quantity; the secure one rejects it.
    [Fact]
    public async Task Negative_quantity_is_rejected_only_in_the_secure_version()
    {
        Assert.Contains("result=saved", await AddNegativeQuantityLineAsync(CodeVariant.Vulnerable));
        Assert.Contains("error=", await AddNegativeQuantityLineAsync(CodeVariant.Secure));
    }
    #endregion

    // 7.2: a new trial starts again from the initial bank account, even if the previous trial changed it.
    [Fact]
    public async Task New_trial_restores_the_initial_bank_account()
    {
        using var factory = new RampartFactory();
        var anna = await StartTrialAsync(factory, "frozen-data", CodeVariant.Vulnerable);
        await LabLogin.LoginAsync(anna, "anna", SeedData.DemoPassword);
        await SubmitFormAsync(anna, "/settings", "/settings/bank-account", new() { ["BankAccount"] = NewBankAccount });

        var next = await StartTrialAsync(factory, "frozen-data", CodeVariant.Vulnerable);
        await LabLogin.LoginAsync(next, "anna", SeedData.DemoPassword);
        var document = await next.GetStringAsync("/invoices/1");

        Assert.Contains(SeedData.PaymentAccount, document);
    }

    // The status transitions allowed for an order (the table used by the secure version).
    [Theory]
    [InlineData(OrderStatus.Draft, OrderStatus.Approved, true)]
    [InlineData(OrderStatus.Approved, OrderStatus.Shipped, true)]
    [InlineData(OrderStatus.Draft, OrderStatus.Shipped, false)]
    [InlineData(OrderStatus.Shipped, OrderStatus.Draft, false)]
    [InlineData(OrderStatus.Cancelled, OrderStatus.Approved, false)]
    [InlineData(OrderStatus.Cancelled, OrderStatus.Shipped, false)]
    public void Order_workflow_allows_only_the_planned_transitions(OrderStatus from, OrderStatus to, bool allowed) =>
        Assert.Equal(allowed, OrderWorkflow.CanMove(from, to));

    private const string NewBankAccount = "IT00X0000000000000000000000";

    // 7.1 — invoice 2 (2026/015), line 3 (the pens): from the edit page opened by hand
    // it tries to set its price to $1.85. Returns where the server redirects.
    private static async Task<string> ChangeIssuedInvoiceLineAsync(CodeVariant variant)
    {
        using var factory = new RampartFactory();
        var mark = await StartTrialAsync(factory, "issued-invoice", variant);
        await LabLogin.LoginAsync(mark, "mark", SeedData.DemoPassword);

        return await SubmitFormAsync(mark, "/invoices/2/edit", "/invoices/2/lines/3",
            new() { ["Quantity"] = "2", ["UnitPrice"] = "1.85" });
    }

    // 7.2 — reads the bank account on the document of invoice 1 (2026/014), changes the company bank account from the
    // "Settings" page, reads the document again: returns true if the bank account of the issued invoice changed.
    private static async Task<bool> BankAccountChangesOnIssuedInvoiceAsync(CodeVariant variant)
    {
        using var factory = new RampartFactory();
        var anna = await StartTrialAsync(factory, "frozen-data", variant);
        await LabLogin.LoginAsync(anna, "anna", SeedData.DemoPassword);

        Assert.Contains(SeedData.PaymentAccount, await anna.GetStringAsync("/invoices/1"));
        Assert.Contains("result=saved", await SubmitFormAsync(anna, "/settings", "/settings/bank-account", new() { ["BankAccount"] = NewBankAccount }));
        return (await anna.GetStringAsync("/invoices/1")).Contains(NewBankAccount);
    }

    // 7.3 — order 6 (ORD-2026-0106): it is approved, a colleague cancels it from another tab, then from the
    // first tab (still showing "Approved") "Ship" is pressed. Returns where the server redirects.
    private static async Task<string> ShipCancelledOrderAsync(CodeVariant variant)
    {
        using var factory = new RampartFactory();
        var mark = await StartTrialAsync(factory, "skipped-state", variant);
        await LabLogin.LoginAsync(mark, "mark", SeedData.DemoPassword);

        var token = await PageTokenAsync(mark, "/orders/6");
        Assert.Contains("result=saved", await PostFormAsync(mark, "/orders/6/status", token, new() { ["Status"] = "Approved" }));
        Assert.Contains("result=saved", await PostFormAsync(mark, "/orders/6/status", token, new() { ["Status"] = "Cancelled" }));
        return await PostFormAsync(mark, "/orders/6/status", token, new() { ["Status"] = "Shipped" });
    }

    // 7.4 — Lumen Optics order 5 (ORD-2026-0105): it tries to add -50 toner (product 2),
    // as after removing min="1" from the field. Returns where the server redirects.
    private static async Task<string> AddNegativeQuantityLineAsync(CodeVariant variant)
    {
        using var factory = new RampartFactory();
        var lumen = await StartTrialAsync(factory, "negative-quantity", variant);
        await LabLogin.LoginAsync(lumen, "lumen", SeedData.DemoPassword);

        return await SubmitFormAsync(lumen, "/portal/orders/5", "/portal/orders/5/lines",
            new() { ["ProductId"] = "2", ["Quantity"] = "-50" });
    }

    // Opens the page, takes the antiforgery token of its form and sends the fields to the action.
    private static async Task<string> SubmitFormAsync(HttpClient client, string page, string action, Dictionary<string, string> fields) =>
        await PostFormAsync(client, action, await PageTokenAsync(client, page), fields);

    private static async Task<string> PageTokenAsync(HttpClient client, string page)
    {
        var html = await client.GetStringAsync(page);
        var token = Regex.Match(html, """name="__RequestVerificationToken"[^>]*?value="(?<t>[^"]+)"|value="(?<t>[^"]+)"[^>]*?name="__RequestVerificationToken" """);
        Assert.True(token.Success, $"No form with a token on the page {page}.");
        return WebUtility.HtmlDecode(token.Groups["t"].Value);
    }

    private static async Task<string> PostFormAsync(HttpClient client, string action, string token, Dictionary<string, string> fields)
    {
        fields["__RequestVerificationToken"] = token;
        using var response = await client.PostAsync(action, new FormUrlEncodedContent(fields));
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        return response.Headers.Location?.OriginalString ?? "";
    }

    // "Start the trial" on the chapter page: writes the trial cookie and tells the Lab
    // which version of the code should answer.
    private static async Task<HttpClient> StartTrialAsync(RampartFactory factory, string caseSlug, CodeVariant variant)
    {
        var client = factory.CreateBrowserClient();
        var token = await LabLogin.GetAntiforgeryTokenAsync(client);
        using var start = await client.PostAsync("/lab/trial/start", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["Chapter"] = "7",
            ["CaseSlug"] = caseSlug,
            ["Variant"] = variant.ToString(),
        }));
        Assert.Equal(HttpStatusCode.Redirect, start.StatusCode);
        return client;
    }
}
