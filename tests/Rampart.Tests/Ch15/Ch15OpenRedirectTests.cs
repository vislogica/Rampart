using System.Net;
using Dapper;
using Rampart.Web.Data;
using Rampart.Web.Lab;
using Microsoft.Extensions.DependencyInjection;

namespace Rampart.Tests.Ch15;

// Chapter 15 — Open redirect and Host header.
// Each test replays what the reader does: starts the trial, then uses Rampart's real sign-in
// (15.1) or the "Forgot your password?" request with the forged host name (15.2).
public class Ch15OpenRedirectTests
{
    private const string AttackerPage = "https://localhost:5002/session-expired";

    // 15.1 — after sign-in, the vulnerable version sends the browser to the external address.
    [Fact]
    public async Task Vulnerable_login_redirects_outside_the_site()
    {
        using var factory = new RampartFactory();
        var client = await StartTrialAsync(factory, "open-redirect", CodeVariant.Vulnerable);

        Assert.Equal(AttackerPage, await LoginWithReturnUrlAsync(client, AttackerPage));
    }

    [Fact]
    public async Task Secure_login_stays_inside_the_site()
    {
        using var factory = new RampartFactory();
        var client = await StartTrialAsync(factory, "open-redirect", CodeVariant.Secure);

        Assert.Equal("/", await LoginWithReturnUrlAsync(client, AttackerPage));
    }

    // Outside the 15.1 trial the sign-in only goes back to internal addresses.
    [Fact]
    public async Task Outside_the_trial_the_login_stays_inside_the_site()
    {
        using var factory = new RampartFactory();
        var client = factory.CreateBrowserClient();

        Assert.Equal("/", await LoginWithReturnUrlAsync(client, AttackerPage));
    }

    // 15.2 — with the forged Host, the email of the vulnerable version points to the attacker's site.
    [Fact]
    public async Task Vulnerable_reset_link_uses_the_forged_host()
    {
        using var factory = new RampartFactory();
        var client = await StartTrialAsync(factory, "host-header", CodeVariant.Vulnerable);

        var body = await RequestResetWithForgedHostAsync(factory, client);

        Assert.Contains("https://localhost:5002/reset-password?token=", body);
    }

    [Fact]
    public async Task Secure_reset_link_uses_the_official_address()
    {
        using var factory = new RampartFactory();
        var client = await StartTrialAsync(factory, "host-header", CodeVariant.Secure);

        var body = await RequestResetWithForgedHostAsync(factory, client);

        Assert.Contains("https://localhost:5001/reset-password?token=", body);
        Assert.DoesNotContain("5002", body);
    }

    // The sign-in page form with ReturnUrl taken from the link in the bait email.
    // Returns where the server sends the browser after sign-in.
    private static async Task<string> LoginWithReturnUrlAsync(HttpClient client, string returnUrl)
    {
        var token = await LabLogin.GetAntiforgeryTokenAsync(client);
        using var response = await client.PostAsync("/auth/login", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["Username"] = "lumen",
            ["Password"] = SeedData.DemoPassword,
            ["ReturnUrl"] = returnUrl,
        }));
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        return response.Headers.Location?.OriginalString ?? "";
    }

    // What the attacker's panel does: "Forgot your password?" for anna, with X-Forwarded-Host.
    // Returns the text of the email that arrived in the fake mailbox.
    private static async Task<string> RequestResetWithForgedHostAsync(RampartFactory factory, HttpClient client)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/forgot-password")
        {
            Content = new FormUrlEncodedContent(new Dictionary<string, string> { ["Username"] = "anna" }),
        };
        request.Headers.Add("X-Forwarded-Host", "localhost:5002");
        using var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

        await using var db = await factory.Services.GetRequiredService<DbConnectionFactory>().OpenAsync();
        return await db.ExecuteScalarAsync<string>(
            "SELECT HtmlBody FROM MailMessage WHERE Subject = 'Reset your password' ORDER BY Id DESC LIMIT 1;") ?? "";
    }

    // "Start the trial" on the chapter page: the trial cookie chooses the version of the code.
    private static async Task<HttpClient> StartTrialAsync(RampartFactory factory, string caseSlug, CodeVariant variant)
    {
        var client = factory.CreateBrowserClient();
        var token = await LabLogin.GetAntiforgeryTokenAsync(client);
        using var start = await client.PostAsync("/lab/trial/start", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["Chapter"] = "15",
            ["CaseSlug"] = caseSlug,
            ["Variant"] = variant.ToString(),
        }));
        Assert.Equal(HttpStatusCode.Redirect, start.StatusCode);
        return client;
    }
}
