using Rampart.Web.Data;
using Rampart.Web.Lab;

namespace Rampart.Tests.Ch01;

// Chapter 1 — Access control.
// Each test replays the Lab's hands-on trial: starts the trial, signs in as Lumen Optics and opens
// the forced address. On the vulnerable version the attack succeeds, on the secure one it does not.
public class Ch01AccessControlTests(RampartFactory factory) : IClassFixture<RampartFactory>
{
    [Fact]
    public async Task Idor_vulnerable_shows_the_order_of_another_customer()
    {
        var html = await OpenAsLumenAsync("idor", CodeVariant.Vulnerable, "/portal/orders/1");

        Assert.Contains("ORD-2026-0101", html);
        Assert.Contains("Greenfield Studio", html);
    }

    [Fact]
    public async Task Idor_secure_says_order_not_found()
    {
        var html = await OpenAsLumenAsync("idor", CodeVariant.Secure, "/portal/orders/1");

        Assert.Contains("Order not found", html);
        Assert.DoesNotContain("ORD-2026-0101", html);
    }

    [Fact]
    public async Task Idor_secure_still_shows_the_customer_own_order()
    {
        var html = await OpenAsLumenAsync("idor", CodeVariant.Secure, "/portal/orders/2");

        Assert.Contains("ORD-2026-0102", html);
    }

    [Fact]
    public async Task Function_level_vulnerable_shows_all_customers_to_a_customer()
    {
        var html = await OpenAsLumenAsync("function-level", CodeVariant.Vulnerable, "/customers");

        Assert.Contains("Northside Hardware", html);
        Assert.Contains("ABA 041000124 ACCT 9150-0567-8901", html);
    }

    [Fact]
    public async Task Function_level_secure_denies_the_list_to_a_customer()
    {
        var html = await OpenAsLumenAsync("function-level", CodeVariant.Secure, "/customers");

        Assert.Contains("Access denied", html);
        Assert.DoesNotContain("Northside Hardware", html);
    }

    [Fact]
    public async Task Outside_a_trial_the_application_uses_the_secure_code()
    {
        var client = await factory.CreateClientAsAsync("lumen");

        var html = await client.GetStringAsync("/portal/orders/1");

        Assert.Contains("Order not found", html);
    }

    [Fact]
    public async Task Staff_still_sees_the_customer_list()
    {
        var client = await factory.CreateClientAsAsync("anna");

        var html = await client.GetStringAsync("/customers");

        Assert.Contains("Northside Hardware", html);
    }

    // The reader's steps: "Start the trial" on the chapter page, sign-in as lumen,
    // then the address typed by hand in the bar.
    private async Task<string> OpenAsLumenAsync(string caseSlug, CodeVariant variant, string path)
    {
        var client = factory.CreateBrowserClient();
        var token = await LabLogin.GetAntiforgeryTokenAsync(client);
        using var start = await client.PostAsync("/lab/trial/start", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["Chapter"] = "1",
            ["CaseSlug"] = caseSlug,
            ["Variant"] = variant.ToString(),
        }));
        Assert.Equal(System.Net.HttpStatusCode.Redirect, start.StatusCode);

        await LabLogin.LoginAsync(client, "lumen", SeedData.DemoPassword);
        return await client.GetStringAsync(path);
    }
}
