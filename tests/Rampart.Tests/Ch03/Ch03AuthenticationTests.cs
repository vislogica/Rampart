using System.Net;
using System.Text.RegularExpressions;
using Rampart.Web.Data;
using Rampart.Web.Lab;

namespace Rampart.Tests.Ch03;

// Chapter 3 — Authentication and sessions.
// Each test replays the Lab's hands-on trial: starts the trial and does what the
// reader would do. On the vulnerable version the attack succeeds, on the secure one it does not.
// Each test has its own RampartFactory (new database and counter): the cases lock or deactivate lumen.
public class Ch03AuthenticationTests
{
    [Fact]
    public async Task Brute_force_vulnerable_lets_the_sixth_attempt_in()
    {
        using var factory = new RampartFactory();
        var client = await StartTrialAsync(factory, "brute-force", CodeVariant.Vulnerable);

        for (var i = 1; i <= 5; i++)
            Assert.Contains("error=1", await PostLoginAsync(client, "lumen", $"attempt{i}"));

        Assert.Equal("/portal", await PostLoginAsync(client, "lumen", SeedData.DemoPassword));
    }

    [Fact]
    public async Task Brute_force_secure_blocks_the_sixth_attempt_even_with_the_right_password()
    {
        using var factory = new RampartFactory();
        var client = await StartTrialAsync(factory, "brute-force", CodeVariant.Secure);

        for (var i = 1; i <= 5; i++)
            Assert.Contains("error=1", await PostLoginAsync(client, "lumen", $"attempt{i}"));

        Assert.Contains("error=2", await PostLoginAsync(client, "lumen", SeedData.DemoPassword));
        var page = await client.GetStringAsync("/login?error=2");
        Assert.Contains("Too many failed attempts", page);
    }

    [Fact]
    public async Task Brute_force_a_new_trial_clears_the_block()
    {
        using var factory = new RampartFactory();
        var client = await StartTrialAsync(factory, "brute-force", CodeVariant.Secure);
        for (var i = 1; i <= 5; i++)
            await PostLoginAsync(client, "lumen", $"attempt{i}");

        var again = await StartTrialAsync(factory, "brute-force", CodeVariant.Secure);

        Assert.Equal("/portal", await PostLoginAsync(again, "lumen", SeedData.DemoPassword));
    }

    [Fact]
    public async Task Stale_session_vulnerable_keeps_the_disabled_user_inside()
    {
        using var factory = new RampartFactory();
        var lumen = await StartTrialAsync(factory, "stale-session", CodeVariant.Vulnerable);
        await LabLogin.LoginAsync(lumen, "lumen", SeedData.DemoPassword);

        await DisableLumenAsAnnaAsync(factory);
        using var response = await lumen.GetAsync("/portal");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("My orders", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Stale_session_secure_sends_the_disabled_user_to_the_login()
    {
        using var factory = new RampartFactory();
        var lumen = await StartTrialAsync(factory, "stale-session", CodeVariant.Secure);
        await LabLogin.LoginAsync(lumen, "lumen", SeedData.DemoPassword);

        await DisableLumenAsAnnaAsync(factory);
        using var response = await lumen.GetAsync("/portal");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains("/login", response.Headers.Location?.OriginalString);
    }

    [Fact]
    public async Task Stale_session_a_new_trial_reactivates_the_user()
    {
        using var factory = new RampartFactory();
        await StartTrialAsync(factory, "stale-session", CodeVariant.Vulnerable);
        await DisableLumenAsAnnaAsync(factory);

        var again = await StartTrialAsync(factory, "stale-session", CodeVariant.Secure);

        Assert.Equal("/portal", await PostLoginAsync(again, "lumen", SeedData.DemoPassword));
    }

    [Fact]
    public async Task Only_an_admin_can_disable_a_user()
    {
        using var factory = new RampartFactory();
        var mark = await factory.CreateClientAsAsync("mark");

        using var page = await mark.GetAsync("/users");

        Assert.NotEqual(HttpStatusCode.OK, page.StatusCode);
    }

    // The second actor of case 3.2: Anna Reed, from another window, presses "Deactivate"
    // on the Lumen Optics row of the /users page.
    private static async Task DisableLumenAsAnnaAsync(RampartFactory factory)
    {
        var anna = await factory.CreateClientAsAsync("anna");
        var page = await anna.GetStringAsync("/users");

        // The table row with the username lumen, and inside it its "Deactivate" form.
        var row = Regex.Matches(page, "<tr>.*?</tr>", RegexOptions.Singleline)
            .Select(m => m.Value)
            .Single(r => r.Contains("<td>lumen</td>"));
        var id = Regex.Match(row, """/users/(?<id>\d+)/active""").Groups["id"].Value;
        var token = Regex.Match(row, """name="__RequestVerificationToken"[^>]*?value="(?<t>[^"]+)"|value="(?<t>[^"]+)"[^>]*?name="__RequestVerificationToken" """).Groups["t"].Value;

        using var response = await anna.PostAsync($"/users/{id}/active", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = WebUtility.HtmlDecode(token),
            ["IsActive"] = "false",
        }));
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
    }

    // The sign-in page form, with its antiforgery token. Returns where the server redirects.
    private static async Task<string> PostLoginAsync(HttpClient client, string username, string password)
    {
        var token = await LabLogin.GetAntiforgeryTokenAsync(client);
        using var response = await client.PostAsync("/auth/login", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["Username"] = username,
            ["Password"] = password,
            ["ReturnUrl"] = "/portal",
        }));
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        return response.Headers.Location?.OriginalString ?? "";
    }

    // "Start the trial" on the chapter page: it lands on the sign-in page.
    private static async Task<HttpClient> StartTrialAsync(RampartFactory factory, string caseSlug, CodeVariant variant)
    {
        var client = factory.CreateBrowserClient();
        var token = await LabLogin.GetAntiforgeryTokenAsync(client);
        using var start = await client.PostAsync("/lab/trial/start", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["Chapter"] = "3",
            ["CaseSlug"] = caseSlug,
            ["Variant"] = variant.ToString(),
        }));
        Assert.Equal(HttpStatusCode.Redirect, start.StatusCode);
        return client;
    }
}
