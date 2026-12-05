using System.Net;
using System.Text.RegularExpressions;
using Dapper;
using Rampart.Web.Chapters.Ch16;
using Rampart.Web.Data;
using Rampart.Web.Lab;
using Microsoft.Extensions.DependencyInjection;

namespace Rampart.Tests.Ch16;

// Chapter 16 — Race conditions.
// Each test replays what the reader does with two tabs: starts the trial, signs in as the case's user
// and presses the same button twice almost at once. The window between check and write is shorter here
// than in the Lab, so as not to slow down the tests.
public class Ch16RaceConditionTests
{
    public Ch16RaceConditionTests() => Ch16Shared.CheckDelay = TimeSpan.FromMilliseconds(300);

    // 16.1 — the single-use coupon WELCOME10 applied from two tabs to Lumen Optics order 5.
    [Fact]
    public async Task Vulnerable_coupon_is_applied_twice()
    {
        using var factory = new RampartFactory();
        var lumen = await StartTrialAsync(factory, "coupon-reuse", CodeVariant.Vulnerable, "lumen");

        var outcomes = await PressTwiceAsync(lumen, "/portal/orders/5", "/portal/orders/5/coupon", new() { ["Code"] = "WELCOME10" });

        Assert.All(outcomes, o => Assert.Contains("coupon=WELCOME10", o));
        Assert.Equal(2L, await ScalarAsync(factory, "SELECT COUNT(*) FROM OrderLine WHERE OrderId = 5 AND Description LIKE 'Coupon discount%';"));
    }

    [Fact]
    public async Task Secure_coupon_is_applied_once()
    {
        using var factory = new RampartFactory();
        var lumen = await StartTrialAsync(factory, "coupon-reuse", CodeVariant.Secure, "lumen");

        var outcomes = await PressTwiceAsync(lumen, "/portal/orders/5", "/portal/orders/5/coupon", new() { ["Code"] = "WELCOME10" });

        Assert.Single(outcomes, o => o.Contains("coupon=WELCOME10"));
        Assert.Single(outcomes, o => o.Contains("-error="));
        Assert.Equal(1L, await ScalarAsync(factory, "SELECT COUNT(*) FROM OrderLine WHERE OrderId = 5 AND Description LIKE 'Coupon discount%';"));
    }

    // 16.2 — "Create invoice" from two tabs on order 3 (ORD-2026-0103), which has no invoices.
    [Fact]
    public async Task Vulnerable_order_gets_two_invoices()
    {
        using var factory = new RampartFactory();
        var mark = await StartTrialAsync(factory, "double-invoice", CodeVariant.Vulnerable, "mark");

        await PressTwiceAsync(mark, "/orders/3", "/orders/3/invoice", []);

        Assert.Equal(2L, await ScalarAsync(factory, "SELECT COUNT(*) FROM Invoice WHERE OrderId = 3;"));
    }

    [Fact]
    public async Task Secure_order_gets_one_invoice()
    {
        using var factory = new RampartFactory();
        var mark = await StartTrialAsync(factory, "double-invoice", CodeVariant.Secure, "mark");

        var outcomes = await PressTwiceAsync(mark, "/orders/3", "/orders/3/invoice", []);

        Assert.Single(outcomes, o => o.Contains("-error="));
        Assert.Equal(1L, await ScalarAsync(factory, "SELECT COUNT(*) FROM Invoice WHERE OrderId = 3;"));
    }

    // Two tabs open on the same page: the same form submitted twice, almost at once.
    // Returns where the server sends each of the two tabs.
    private static async Task<string[]> PressTwiceAsync(HttpClient client, string page, string action, Dictionary<string, string> fields)
    {
        var html = await client.GetStringAsync(page);
        var token = Regex.Match(html, """name="__RequestVerificationToken"[^>]*?value="(?<t>[^"]+)"|value="(?<t>[^"]+)"[^>]*?name="__RequestVerificationToken" """);
        Assert.True(token.Success, $"No form with a token on the page {page}.");
        fields["__RequestVerificationToken"] = WebUtility.HtmlDecode(token.Groups["t"].Value);

        async Task<string> PressAsync()
        {
            using var response = await client.PostAsync(action, new FormUrlEncodedContent(fields));
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
            return response.Headers.Location?.OriginalString ?? "";
        }
        return await Task.WhenAll(PressAsync(), PressAsync());
    }

    private static async Task<long> ScalarAsync(RampartFactory factory, string sql)
    {
        await using var db = await factory.Services.GetRequiredService<DbConnectionFactory>().OpenAsync();
        return await db.ExecuteScalarAsync<long>(sql);
    }

    private static async Task<HttpClient> StartTrialAsync(RampartFactory factory, string caseSlug, CodeVariant variant, string username)
    {
        var client = factory.CreateBrowserClient();
        var token = await LabLogin.GetAntiforgeryTokenAsync(client);
        using var start = await client.PostAsync("/lab/trial/start", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["Chapter"] = "16",
            ["CaseSlug"] = caseSlug,
            ["Variant"] = variant.ToString(),
        }));
        Assert.Equal(HttpStatusCode.Redirect, start.StatusCode);
        await LabLogin.LoginAsync(client, username, SeedData.DemoPassword);
        return client;
    }
}
