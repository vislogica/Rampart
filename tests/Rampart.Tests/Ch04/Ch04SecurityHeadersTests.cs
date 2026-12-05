using System.Net;
using Rampart.Web.Data;
using Rampart.Web.Lab;

namespace Rampart.Tests.Ch04;

// Chapter 4 — Configuration and security headers.
// Each test replays the Lab's hands-on trial: starts the trial and does what the reader's
// browser would do. On the vulnerable version the attack succeeds, on the secure one it does not.
public class Ch04SecurityHeadersTests
{
    private const string AttackerOrigin = "https://localhost:5002";

    // Case 4.1: without the framing headers, the "Users" page can be framed.
    [Fact]
    public async Task Clickjacking_vulnerable_page_has_no_anti_framing_headers()
    {
        using var factory = new RampartFactory();
        var anna = await StartTrialAsync(factory, "clickjacking", CodeVariant.Vulnerable);
        await LabLogin.LoginAsync(anna, "anna", SeedData.DemoPassword);

        using var response = await anna.GetAsync("/users");

        Assert.False(response.Headers.Contains("X-Frame-Options"));
        var csp = response.Headers.TryGetValues("Content-Security-Policy", out var v) ? string.Join("", v) : "";
        Assert.DoesNotContain("frame-ancestors", csp);
    }

    // Case 4.1: the secure version forbids every site from showing the page in a frame.
    [Fact]
    public async Task Clickjacking_secure_page_forbids_framing()
    {
        using var factory = new RampartFactory();
        var anna = await StartTrialAsync(factory, "clickjacking", CodeVariant.Secure);
        await LabLogin.LoginAsync(anna, "anna", SeedData.DemoPassword);

        using var response = await anna.GetAsync("/users");

        Assert.Equal("DENY", string.Join("", response.Headers.GetValues("X-Frame-Options")));
        Assert.Contains("frame-ancestors 'none'", string.Join("", response.Headers.GetValues("Content-Security-Policy")));
    }

    // Case 4.2: the vulnerable version grants the CORS permission to the attacker's site.
    [Fact]
    public async Task Open_cors_vulnerable_lets_the_attacker_site_read_the_data()
    {
        using var factory = new RampartFactory();
        var allowOrigin = await ReadSummaryAsAttackerAsync(factory, CodeVariant.Vulnerable);
        Assert.Equal(AttackerOrigin, allowOrigin);
    }

    // Case 4.2: the secure version does not grant the permission to an origin that is not allowed.
    [Fact]
    public async Task Open_cors_secure_denies_the_attacker_site()
    {
        using var factory = new RampartFactory();
        var allowOrigin = await ReadSummaryAsAttackerAsync(factory, CodeVariant.Secure);
        Assert.True(string.IsNullOrEmpty(allowOrigin), allowOrigin);
    }

    // Lumen Optics signed in; a page of the attacker's site requests the summary with its
    // Origin. Returns the CORS permission (Access-Control-Allow-Origin) the server grants.
    private static async Task<string> ReadSummaryAsAttackerAsync(RampartFactory factory, CodeVariant variant)
    {
        var lumen = await StartTrialAsync(factory, "open-cors", variant);
        await LabLogin.LoginAsync(lumen, "lumen", SeedData.DemoPassword);

        using var request = new HttpRequestMessage(HttpMethod.Get, "/portal/api/status");
        request.Headers.Add("Origin", AttackerOrigin);
        using var response = await lumen.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        return response.Headers.TryGetValues("Access-Control-Allow-Origin", out var v) ? string.Join("", v) : "";
    }

    // "Start the trial" on the chapter page: it lands on the sign-in page.
    private static async Task<HttpClient> StartTrialAsync(RampartFactory factory, string caseSlug, CodeVariant variant)
    {
        var client = factory.CreateBrowserClient();
        var token = await LabLogin.GetAntiforgeryTokenAsync(client);
        using var start = await client.PostAsync("/lab/trial/start", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["Chapter"] = "4",
            ["CaseSlug"] = caseSlug,
            ["Variant"] = variant.ToString(),
        }));
        Assert.Equal(HttpStatusCode.Redirect, start.StatusCode);
        return client;
    }
}
