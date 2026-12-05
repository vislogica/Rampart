using System.Net;
using System.Net.Http.Headers;
using System.Text.RegularExpressions;
using Rampart.Web.Chapters.Ch10;
using Rampart.Web.Chapters.Ch10.Scenarios;
using Rampart.Web.Chapters.Ch10.Secure;
using Rampart.Web.Data;
using Rampart.Web.Lab;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Primitives;

namespace Rampart.Tests.Ch10;

// Chapter 10 — Resource consumption and denial of service.
// Each test replays what the reader does on the pages: starts the trial, signs in as an operator and uses
// the real form. The server goes back to the page with the measured effect in the address: that is what
// is checked. Time is not measured (it depends on the machine).
public class Ch10ResourceConsumptionTests
{
    // 10.1 — the 24-byte image that declares 5000×5000, taken from the test file's address.
    [Fact]
    public async Task Vulnerable_image_check_allocates_memory_from_a_tiny_file()
    {
        using var factory = new RampartFactory();
        var mark = await StartTrialAsMarioAsync(factory, "huge-image", CodeVariant.Vulnerable);

        var result = await UploadTestImageAsync(mark);

        Assert.Equal("24", result["bytes"]);
        Assert.True(long.Parse(result["mb"]!) >= 50, result.ToString());
    }

    [Fact]
    public async Task Secure_image_check_rejects_the_declared_size_without_allocating()
    {
        using var factory = new RampartFactory();
        var mark = await StartTrialAsMarioAsync(factory, "huge-image", CodeVariant.Secure);

        var result = await UploadTestImageAsync(mark);

        Assert.Equal("TooManyPixels", result["check"]);
        Assert.False(result.ContainsKey("mb"));
    }

    // 10.2 — the attack text: the vulnerable version matches it (slowly), the secure one
    // stops it with the timeout.
    [Fact]
    public async Task Vulnerable_validation_runs_the_regex_on_the_attack_text()
    {
        using var factory = new RampartFactory();
        var mark = await StartTrialAsMarioAsync(factory, "slow-regex", CodeVariant.Vulnerable);

        var result = await ValidateAsync(mark, SlowRegexCase.Payload);

        Assert.Equal("NotValid", result["result"]);
    }

    [Fact]
    public async Task Secure_validation_times_out_on_the_attack_text()
    {
        using var factory = new RampartFactory();
        var mark = await StartTrialAsMarioAsync(factory, "slow-regex", CodeVariant.Secure);

        var result = await ValidateAsync(mark, SlowRegexCase.Payload);

        Assert.Equal("TimedOut", result["result"]);
    }

    // 10.3 — the export beyond the limit, requested from the address bar.
    [Fact]
    public async Task Vulnerable_export_builds_everything_in_memory()
    {
        using var factory = new RampartFactory();
        var mark = await StartTrialAsMarioAsync(factory, "unbounded-export", CodeVariant.Vulnerable);

        var result = await ExportAsync(mark, StreamingZipExport.MaxEntries + 1);

        Assert.True(long.Parse(result["kb"]!) > 0);
    }

    [Fact]
    public async Task Secure_export_stops_at_the_limit()
    {
        using var factory = new RampartFactory();
        var mark = await StartTrialAsMarioAsync(factory, "unbounded-export", CodeVariant.Secure);

        var result = await ExportAsync(mark, StreamingZipExport.MaxEntries + 1);

        Assert.Contains("too large", result["error"].ToString());
    }

    // The secure validation, apart from the addresses, uses the right defense in every case.
    [Fact]
    public void Safe_validation_uses_the_right_defense()
    {
        Assert.Equal(SafeTextValidator.Outcome.TimedOut, SafeTextValidator.Check(SlowRegexCase.Payload));

        string tooLong = new string('a', SafeTextValidator.MaxLength + 1);
        Assert.Equal(SafeTextValidator.Outcome.TooLong, SafeTextValidator.Check(tooLong));

        Assert.Equal(SafeTextValidator.Outcome.Valid, SafeTextValidator.Check("aaaa"));
        Assert.Equal(SafeTextValidator.Outcome.NotValid, SafeTextValidator.Check("abc"));
    }

    // The test file downloaded from the Lab is a 24-byte PNG header that declares 5000×5000.
    [Fact]
    public void Test_image_declares_a_huge_size_in_24_bytes()
    {
        byte[] file = Ch10Header.PngHeader(5000, 5000);

        Assert.Equal(24, file.Length);
        Assert.Equal(ImageSizeGuard.Result.TooManyPixels, ImageSizeGuard.Check(new MemoryStream(file), file.Length));
    }

    // Downloads the test file and uploads it with "Check an image" on the Documents page.
    private static async Task<Dictionary<string, StringValues>> UploadTestImageAsync(HttpClient client)
    {
        byte[] image = await client.GetByteArrayAsync("/lab/file/huge-image.png");

        using var content = new MultipartFormDataContent();
        content.Add(new StringContent(await PageTokenAsync(client, "/documents")), "__RequestVerificationToken");
        var fileContent = new ByteArrayContent(image);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        content.Add(fileContent, "file", "huge-image.png");
        using var response = await client.PostAsync("/documents/check-image", content);
        return BackToPage(response, "/documents");
    }

    // "Check a text" on the Documents page.
    private static async Task<Dictionary<string, StringValues>> ValidateAsync(HttpClient client, string text)
    {
        using var response = await client.PostAsync("/notes/validate", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = await PageTokenAsync(client, "/documents"),
            ["text"] = text,
        }));
        return BackToPage(response, "/documents");
    }

    // The export with the number written in the address bar.
    private static async Task<Dictionary<string, StringValues>> ExportAsync(HttpClient client, int count)
    {
        using var response = await client.GetAsync($"/orders/export?count={count}");
        return BackToPage(response, "/orders");
    }

    // The server goes back to the page with the measurement in the address: it is read from there.
    private static Dictionary<string, StringValues> BackToPage(HttpResponseMessage response, string page)
    {
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        string location = response.Headers.Location?.OriginalString ?? "";
        Assert.StartsWith(page + "?", location);
        return QueryHelpers.ParseQuery(location[location.IndexOf('?')..]);
    }

    private static async Task<string> PageTokenAsync(HttpClient client, string page)
    {
        var html = await client.GetStringAsync(page);
        var token = Regex.Match(html, """name="__RequestVerificationToken"[^>]*?value="(?<t>[^"]+)"|value="(?<t>[^"]+)"[^>]*?name="__RequestVerificationToken" """);
        Assert.True(token.Success, $"No form with a token on the page {page}.");
        return WebUtility.HtmlDecode(token.Groups["t"].Value);
    }

    private static async Task<HttpClient> StartTrialAsMarioAsync(RampartFactory factory, string caseSlug, CodeVariant variant)
    {
        var client = factory.CreateBrowserClient();
        var token = await LabLogin.GetAntiforgeryTokenAsync(client);
        using var start = await client.PostAsync("/lab/trial/start", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["Chapter"] = "10",
            ["CaseSlug"] = caseSlug,
            ["Variant"] = variant.ToString(),
        }));
        Assert.Equal(HttpStatusCode.Redirect, start.StatusCode);
        await LabLogin.LoginAsync(client, "mark", SeedData.DemoPassword);
        return client;
    }
}
