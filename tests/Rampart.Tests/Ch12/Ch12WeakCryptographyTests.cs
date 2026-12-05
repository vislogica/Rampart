using System.Net;
using System.Text.RegularExpressions;
using Dapper;
using Rampart.Web.Chapters.Ch12.Secure;
using Rampart.Web.Chapters.Ch12.Vulnerable;
using Rampart.Web.Data;
using Rampart.Web.Lab;
using Microsoft.Extensions.DependencyInjection;

namespace Rampart.Tests.Ch12;

// Chapter 12 — Weak cryptography.
// The tests replay what the reader does on the "Users" page: starts the trial, signs in as Anna
// Reed and uses the real forms; then looks at the database (the hashes) and the fake mailbox (the codes).
// Plus two direct checks on the generators.
public class Ch12WeakCryptographyTests
{
    // 12.1 — with MD5 two users with the same password have the same hash.
    [Fact]
    public async Task Vulnerable_hash_is_the_same_for_two_users()
    {
        using var factory = new RampartFactory();
        var anna = await StartTrialAsAnnaAsync(factory, "weak-hash", CodeVariant.Vulnerable);

        var (first, second) = await AddTwoUsersWithTheSamePasswordAsync(factory, anna);

        Assert.Equal(first, second);
        Assert.Equal("482C811DA5D5B4BC6D497FFA98491E38", first);
    }

    // 12.1 — with PBKDF2 and a random salt, the two hashes of the same password are different.
    [Fact]
    public async Task Secure_hash_is_different_for_two_users()
    {
        using var factory = new RampartFactory();
        var anna = await StartTrialAsAnnaAsync(factory, "weak-hash", CodeVariant.Secure);

        var (first, second) = await AddTwoUsersWithTheSamePasswordAsync(factory, anna);

        Assert.NotEqual(first, second);
    }

    // 12.2 — the vulnerable codes sent together are identical, only 8 digits long (System.Random).
    [Fact]
    public async Task Vulnerable_reset_codes_sent_together_are_identical()
    {
        using var factory = new RampartFactory();
        var anna = await StartTrialAsAnnaAsync(factory, "predictable-token", CodeVariant.Vulnerable);

        var codes = await SendResetCodesAsync(factory, anna, "mark", "lumen", "greenfield");

        Assert.Equal(3, codes.Count);
        Assert.Single(codes.Distinct());
        Assert.Matches("^[0-9]{8}$", codes[0]);
    }

    // 12.2 — the secure codes are long and all different (RandomNumberGenerator).
    [Fact]
    public async Task Secure_reset_codes_are_long_and_all_different()
    {
        using var factory = new RampartFactory();
        var anna = await StartTrialAsAnnaAsync(factory, "predictable-token", CodeVariant.Secure);

        var codes = await SendResetCodesAsync(factory, anna, "mark", "lumen", "greenfield");

        Assert.Equal(3, codes.Distinct().Count());
        Assert.All(codes, c => Assert.True(c.Length > 8, c));
    }

    // The book's example: with the same seed System.Random always gives the same code.
    [Fact]
    public void Same_seed_gives_the_same_reset_code_as_in_the_book()
    {
        Assert.Equal("62422782", WeakToken.Create(1792750530));
        Assert.Equal("62422782", WeakToken.Create(1792750530));
        Assert.Equal("10180250", WeakToken.Create(1792750529));
        Assert.Equal("14665313", WeakToken.Create(1792750531));
    }

    // RandomNumberGenerator, instead, gives a different code every time.
    [Fact]
    public void Secure_reset_codes_are_always_different()
    {
        string first = ResetToken.Create().Token;
        string second = ResetToken.Create().Token;

        Assert.NotEqual(first, second);
    }

    // "Add a user" twice, test1 and test2 with password123; then the two hashes in the database.
    private static async Task<(string, string)> AddTwoUsersWithTheSamePasswordAsync(RampartFactory factory, HttpClient anna)
    {
        foreach (var username in new[] { "test1", "test2" })
        {
            string location = await PostFormAsync(anna, "/users", "/users/new", new()
            {
                ["Username"] = username,
                ["Password"] = "password123",
            });
            Assert.Contains("result=saved", location);
        }

        await using var db = await factory.Services.GetRequiredService<DbConnectionFactory>().OpenAsync();
        var hashes = (await db.QueryAsync<string>(
            "SELECT PasswordHash FROM AppUser WHERE Username IN ('test1', 'test2') ORDER BY Username;")).AsList();
        return (hashes[0], hashes[1]);
    }

    // Checks the users and presses "Send the reset code to the selected users"; then reads the codes in the fake mailbox emails.
    private static async Task<List<string>> SendResetCodesAsync(RampartFactory factory, HttpClient anna, params string[] usernames)
    {
        await using var db = await factory.Services.GetRequiredService<DbConnectionFactory>().OpenAsync();
        var ids = (await db.QueryAsync<int>("SELECT Id FROM AppUser WHERE Username IN @usernames;", new { usernames })).AsList();

        string token = await PageTokenAsync(anna, "/users");
        var fields = new List<KeyValuePair<string, string>> { new("__RequestVerificationToken", token) };
        fields.AddRange(ids.Select(id => new KeyValuePair<string, string>("UserIds", id.ToString())));
        using var response = await anna.PostAsync("/users/reset-password", new FormUrlEncodedContent(fields));
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains($"sent={ids.Count}", response.Headers.Location?.OriginalString);

        var bodies = await db.QueryAsync<string>("SELECT HtmlBody FROM MailMessage WHERE Subject LIKE '%reset your password%';");
        return bodies.Select(b => Regex.Match(b, @"your password is: (?<c>\S+)").Groups["c"].Value).ToList();
    }

    private static async Task<string> PostFormAsync(HttpClient client, string page, string action, Dictionary<string, string> fields)
    {
        fields["__RequestVerificationToken"] = await PageTokenAsync(client, page);
        using var response = await client.PostAsync(action, new FormUrlEncodedContent(fields));
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        return response.Headers.Location?.OriginalString ?? "";
    }

    private static async Task<string> PageTokenAsync(HttpClient client, string page)
    {
        var html = await client.GetStringAsync(page);
        var token = Regex.Match(html, """name="__RequestVerificationToken"[^>]*?value="(?<t>[^"]+)"|value="(?<t>[^"]+)"[^>]*?name="__RequestVerificationToken" """);
        Assert.True(token.Success, $"No form with a token on the page {page}.");
        return WebUtility.HtmlDecode(token.Groups["t"].Value);
    }

    private static async Task<HttpClient> StartTrialAsAnnaAsync(RampartFactory factory, string caseSlug, CodeVariant variant)
    {
        var client = factory.CreateBrowserClient();
        var token = await LabLogin.GetAntiforgeryTokenAsync(client);
        using var start = await client.PostAsync("/lab/trial/start", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["Chapter"] = "12",
            ["CaseSlug"] = caseSlug,
            ["Variant"] = variant.ToString(),
        }));
        Assert.Equal(HttpStatusCode.Redirect, start.StatusCode);
        await LabLogin.LoginAsync(client, "anna", SeedData.DemoPassword);
        return client;
    }
}
