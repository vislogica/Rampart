using System.Net;
using System.Text.RegularExpressions;
using Rampart.Web.Chapters.Ch13;
using Rampart.Web.Data;
using Rampart.Web.Lab;

namespace Rampart.Tests.Ch13;

// Chapter 13 — Error and exception handling.
// Each test replays what the reader does on the pages: starts the trial, signs in as the case's user
// and uses the real form (13.1) or the address bar (13.2).
public class Ch13ErrorHandlingTests
{
    // 13.1 — the vulnerable version shows the technical text of the database exception in the error dialog.
    [Fact]
    public async Task Vulnerable_error_leaks_database_details()
    {
        using var factory = new RampartFactory();
        var anna = await StartTrialAsync(factory, "error-details", CodeVariant.Vulnerable, "anna");

        var page = await IssueDraftWithUsedNumberAsync(anna);

        Assert.Contains("Invoice", page);
        Assert.Contains("constraint", page, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Secure_error_shows_only_a_generic_message()
    {
        using var factory = new RampartFactory();
        var anna = await StartTrialAsync(factory, "error-details", CodeVariant.Secure, "anna");

        var page = await IssueDraftWithUsedNumberAsync(anna);

        Assert.Contains("Support reference", page);
        Assert.DoesNotContain("SqliteException", page);
        Assert.DoesNotContain("constraint", page, StringComparison.OrdinalIgnoreCase);
    }

    // 13.1 — with the suggested number (the first free one) the draft is issued and it goes back to the list.
    [Fact]
    public async Task Draft_is_issued_with_a_free_number()
    {
        using var factory = new RampartFactory();
        var anna = await StartTrialAsync(factory, "error-details", CodeVariant.Secure, "anna");

        using var response = await IssueDraftAsync(anna, 16);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains("2026/016", await anna.GetStringAsync("/invoices"));
    }

    // 13.2 — the vulnerable version, when the check fails with an error, grants access (fail open).
    [Fact]
    public async Task Vulnerable_note_is_served_on_a_failed_check()
    {
        using var factory = new RampartFactory();
        var mark = await StartTrialAsync(factory, "fail-open", CodeVariant.Vulnerable, "mark");

        using var response = await mark.GetAsync("/orders/1/note");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Private note", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Secure_note_is_denied_on_a_failed_check()
    {
        using var factory = new RampartFactory();
        var mark = await StartTrialAsync(factory, "fail-open", CodeVariant.Secure, "mark");

        using var response = await mark.GetAsync("/orders/1/note");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    // "Issue the invoice" on draft 3 (Sunrise Bakery) with number 14, already used by 2026/014.
    // The server goes back to the draft page, which opens the dialog with the message: that is what is read.
    private static async Task<string> IssueDraftWithUsedNumberAsync(HttpClient client)
    {
        using var response = await IssueDraftAsync(client, 14);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        string location = response.Headers.Location?.OriginalString ?? "";
        Assert.StartsWith("/invoices/3/edit?issue-error=", location);
        string key = location[(location.IndexOf('=') + 1)..];
        return Ch13Shared.FindError(key) ?? "";
    }

    private static async Task<HttpResponseMessage> IssueDraftAsync(HttpClient client, int number)
    {
        var page = await client.GetStringAsync("/invoices/3/edit");
        var form = Regex.Match(page, """<form[^>]*action="/invoices/issue".*?</form>""", RegexOptions.Singleline).Value;
        var token = Regex.Match(form, """name="__RequestVerificationToken"[^>]*?value="(?<t>[^"]+)"|value="(?<t>[^"]+)"[^>]*?name="__RequestVerificationToken" """);
        Assert.True(token.Success, "The \"Issue the invoice\" box is not on the draft page.");

        return await client.PostAsync("/invoices/issue", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = WebUtility.HtmlDecode(token.Groups["t"].Value),
            ["InvoiceId"] = "3",
            ["Year"] = "2026",
            ["Number"] = number.ToString(),
        }));
    }

    private static async Task<HttpClient> StartTrialAsync(RampartFactory factory, string caseSlug, CodeVariant variant, string username)
    {
        var client = factory.CreateBrowserClient();
        var token = await LabLogin.GetAntiforgeryTokenAsync(client);
        using var start = await client.PostAsync("/lab/trial/start", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["Chapter"] = "13",
            ["CaseSlug"] = caseSlug,
            ["Variant"] = variant.ToString(),
        }));
        Assert.Equal(HttpStatusCode.Redirect, start.StatusCode);
        await LabLogin.LoginAsync(client, username, SeedData.DemoPassword);
        return client;
    }
}
