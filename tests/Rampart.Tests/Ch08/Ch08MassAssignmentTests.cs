using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Dapper;
using Rampart.Web.Data;
using Rampart.Web.Lab;
using Microsoft.Extensions.DependencyInjection;

namespace Rampart.Tests.Ch08;

// Chapter 8 — Mass assignment and overposting.
// Each test replays what the reader does in the browser: starts the trial (so the Lab knows which
// version of the code to use), signs in as Lumen Optics and does what the reader does: for the profile (8.1) it calls
// the API as from the console, for the order line (8.2) it opens the confirmation page and submits its form.
public class Ch08MassAssignmentTests
{
    // 8.1: in the vulnerable version the "role" field gets through and the customer becomes an administrator.
    [Fact]
    public async Task Role_field_is_ignored_only_in_the_secure_version()
    {
        Assert.Equal((HttpStatusCode.NoContent, 0L), await SendRoleAsync(CodeVariant.Vulnerable));
        Assert.Equal((HttpStatusCode.BadRequest, 2L), await SendRoleAsync(CodeVariant.Secure));
    }

    // 8.1: the "My profile" page reads the role from the database: after the successful attack it says "Administrator".
    [Fact]
    public async Task Profile_page_shows_the_new_role_after_the_vulnerable_update()
    {
        using var factory = new RampartFactory();
        var lumen = await StartTrialAsLumenAsync(factory, "role-escalation", CodeVariant.Vulnerable);
        Assert.Contains("Customer", await lumen.GetStringAsync("/account"));

        var profile = await lumen.GetFromJsonAsync<JsonObject>("/account/profile");
        profile!["role"] = 0;
        using var response = await lumen.PutAsJsonAsync("/account/profile", profile);

        Assert.Contains("Administrator", await lumen.GetStringAsync("/account"));
    }

    // 8.1: the vulnerable version also returns the password hash; the secure one only name and email.
    [Fact]
    public async Task Profile_exposes_the_password_hash_only_in_the_vulnerable_version()
    {
        Assert.Contains("passwordHash", await ReadProfileFieldsAsync(CodeVariant.Vulnerable));
        Assert.Equal(["displayName", "email"], await ReadProfileFieldsAsync(CodeVariant.Secure));
    }

    // 8.2: in the vulnerable version the price written by the customer ends up in the order; in the secure one
    // the line still goes in, but at the list price.
    [Fact]
    public async Task Client_price_is_ignored_only_in_the_secure_version()
    {
        Assert.Equal(0.01m, await SendClientPriceAsync(CodeVariant.Vulnerable));
        Assert.Equal(64.00m, await SendClientPriceAsync(CodeVariant.Secure));
    }

    // Outside a trial the secure version answers.
    [Fact]
    public async Task Outside_a_trial_the_secure_version_answers()
    {
        using var factory = new RampartFactory();
        var lumen = factory.CreateBrowserClient();
        await LabLogin.LoginAsync(lumen, "lumen", SeedData.DemoPassword);

        var profile = await lumen.GetFromJsonAsync<JsonObject>("/account/profile");

        Assert.Equal(["displayName", "email"], profile!.Select(p => p.Key));
    }

    private static async Task<string[]> ReadProfileFieldsAsync(CodeVariant variant)
    {
        using var factory = new RampartFactory();
        var lumen = await StartTrialAsLumenAsync(factory, "role-escalation", variant);
        var profile = await lumen.GetFromJsonAsync<JsonObject>("/account/profile");
        return profile!.Select(p => p.Key).ToArray();
    }

    // 8.1 — reads the profile, sends it back with "role": 0; returns the response and the role in the database.
    private static async Task<(HttpStatusCode, long)> SendRoleAsync(CodeVariant variant)
    {
        using var factory = new RampartFactory();
        var lumen = await StartTrialAsLumenAsync(factory, "role-escalation", variant);

        var profile = await lumen.GetFromJsonAsync<JsonObject>("/account/profile");
        profile!["displayName"] = "Lumen Optics Inc.";
        profile["role"] = 0;
        using var response = await lumen.PutAsJsonAsync("/account/profile", profile);

        long role = await QueryAsync<long>(factory, "SELECT Role FROM AppUser WHERE Username = 'lumen';");
        return (response.StatusCode, role);
    }

    // 8.2 — Lumen Optics order 5 (ORD-2026-0105): the confirmation page opened with price=0.01 in the address,
    // then "Confirm". Returns the price at which the line of 50 toners ended up in the order.
    private static async Task<decimal> SendClientPriceAsync(CodeVariant variant)
    {
        using var factory = new RampartFactory();
        var lumen = await StartTrialAsLumenAsync(factory, "client-price", variant);

        var page = await lumen.GetStringAsync("/portal/cart?order=5&product=2&description=Black+toner+for+laser+printer&quantity=50&price=0.01");
        var field = (string name) => WebUtility.HtmlDecode(Regex.Match(page, $"""name="{name}"[^>]*?value="(?<v>[^"]*)"|value="(?<v>[^"]*)"[^>]*?name="{name}" """).Groups["v"].Value);
        using var response = await lumen.PostAsync("/portal/api/orders/5/lines", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = field("__RequestVerificationToken"),
            ["ProductId"] = field("ProductId"),
            ["Description"] = field("Description"),
            ["Quantity"] = field("Quantity"),
            ["UnitPrice"] = field("UnitPrice"),
        }));
        Assert.Contains("result=saved", response.Headers.Location?.OriginalString);

        return await QueryAsync<decimal>(factory, "SELECT UnitPrice FROM OrderLine WHERE OrderId = 5 AND Quantity = 50;");
    }

    private static async Task<T> QueryAsync<T>(RampartFactory factory, string sql)
    {
        await using var db = await factory.Services.GetRequiredService<DbConnectionFactory>().OpenAsync();
        return await db.ExecuteScalarAsync<T>(sql) ?? throw new InvalidOperationException("No value.");
    }

    // "Start the trial" on the chapter page, then the sign-in as Lumen Optics.
    private static async Task<HttpClient> StartTrialAsLumenAsync(RampartFactory factory, string caseSlug, CodeVariant variant)
    {
        var client = factory.CreateBrowserClient();
        var token = await LabLogin.GetAntiforgeryTokenAsync(client);
        using var start = await client.PostAsync("/lab/trial/start", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["Chapter"] = "8",
            ["CaseSlug"] = caseSlug,
            ["Variant"] = variant.ToString(),
        }));
        Assert.Equal(HttpStatusCode.Redirect, start.StatusCode);
        await LabLogin.LoginAsync(client, "lumen", SeedData.DemoPassword);
        return client;
    }
}
