using System.Net;
using System.Net.Http.Headers;
using System.Text.RegularExpressions;
using Rampart.Web.Chapters.Ch09;
using Rampart.Web.Data;
using Rampart.Web.Lab;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.DependencyInjection;

namespace Rampart.Tests.Ch09;

// Chapter 9 — Upload, download and path traversal.
// Each test replays what the reader does in the browser: starts the trial (so the Lab knows
// which version of the code to use), signs in as Mark Bishop (staff) and calls the real address.
public class Ch09FileHandlingTests
{
    private const string EvilUploadName = "../outside-documents.pdf";
    private const string SecretName = "../" + Ch09Module.SecretFileName;

    // 9.1 — in the vulnerable version the uploaded file escapes the documents folder.
    [Fact]
    public async Task Vulnerable_upload_escapes_the_documents_folder()
    {
        using var factory = new RampartFactory();
        var root = Path.GetFullPath(factory.Services.GetRequiredService<DocumentStore>().Root);
        var mark = await StartTrialAsMarioAsync(factory, "upload-path-traversal", CodeVariant.Vulnerable);

        var path = await UploadAndReadPathAsync(mark, EvilUploadName);

        Assert.False(path.StartsWith(root, StringComparison.OrdinalIgnoreCase), path);
        TryDelete(path);
    }

    // 9.1 — in the secure version the file stays inside the folder, with a name decided by the server.
    [Fact]
    public async Task Secure_upload_stays_inside_with_a_server_chosen_name()
    {
        using var factory = new RampartFactory();
        var root = Path.GetFullPath(factory.Services.GetRequiredService<DocumentStore>().Root);
        var mark = await StartTrialAsMarioAsync(factory, "upload-path-traversal", CodeVariant.Secure);

        var path = await UploadAndReadPathAsync(mark, EvilUploadName);

        Assert.StartsWith(root, path);
        Assert.DoesNotContain("outside-documents", Path.GetFileName(path));
    }

    // 9.2 — in the vulnerable version the name with ".." reads the confidential file out of place.
    [Fact]
    public async Task Vulnerable_download_reads_a_file_outside_the_folder()
    {
        using var factory = new RampartFactory();
        var mark = await StartTrialAsMarioAsync(factory, "download-path-traversal", CodeVariant.Vulnerable);

        using var response = await mark.GetAsync(DownloadUrl(SecretName));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("FAKE-SECRET", await response.Content.ReadAsStringAsync());
    }

    // 9.2 — in the secure version that name is not among the order's documents: nothing to read.
    [Fact]
    public async Task Secure_download_refuses_a_name_that_is_not_a_document_of_the_order()
    {
        using var factory = new RampartFactory();
        var mark = await StartTrialAsMarioAsync(factory, "download-path-traversal", CodeVariant.Secure);

        using var response = await mark.GetAsync(DownloadUrl(SecretName));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    // Outside a trial: the order's sample document downloads (secure version)...
    [Fact]
    public async Task Outside_a_trial_the_example_document_downloads()
    {
        using var factory = new RampartFactory();
        var mark = await factory.CreateClientAsAsync("mark");

        using var response = await mark.GetAsync(DownloadUrl(Ch09Module.DemoDocumentName));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    // ...and a name with ".." is rejected (outside a trial the secure version answers).
    [Fact]
    public async Task Outside_a_trial_a_traversal_name_is_refused()
    {
        using var factory = new RampartFactory();
        var mark = await factory.CreateClientAsAsync("mark");

        using var response = await mark.GetAsync(DownloadUrl(SecretName));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    // A normal upload (secure version) ends up with a random name: nothing from the user's name.
    [Fact]
    public async Task A_valid_upload_is_stored_with_a_server_chosen_name()
    {
        using var factory = new RampartFactory();
        var mark = await factory.CreateClientAsAsync("mark");

        var path = await UploadAndReadPathAsync(mark, "invoice.pdf");

        Assert.DoesNotContain("invoice", Path.GetFileName(path));
        Assert.EndsWith(".pdf", path);
    }

    // An extension that is not allowed is rejected (secure version).
    [Fact]
    public async Task An_extension_that_is_not_allowed_is_refused()
    {
        using var factory = new RampartFactory();
        var mark = await factory.CreateClientAsAsync("mark");

        using var response = await UploadAsync(mark, "program.exe", "application/octet-stream", [1, 2, 3]);

        Assert.Contains("error=", response.Headers.Location?.OriginalString);
    }

    // The last defense (PathFor) keeps every name inside the documents folder.
    [Fact]
    public void The_path_check_keeps_every_name_inside_the_documents_folder()
    {
        using var factory = new RampartFactory();
        var store = factory.Services.GetRequiredService<DocumentStore>();

        var escaping = string.Join(Path.DirectorySeparatorChar, Enumerable.Repeat("..", 6)) +
                       Path.DirectorySeparatorChar + "outside.txt";

        Assert.Throws<InvalidOperationException>(() => store.PathFor(escaping));

        var inside = store.PathFor("abc123.pdf");
        Assert.StartsWith(Path.GetFullPath(store.Root), inside);
    }

    private static string DownloadUrl(string name) =>
        $"/orders/{Ch09Module.TrialOrderId}/documents/content?name={Uri.EscapeDataString(name)}";

    // The "Attach" form: any PDF, with the name written in the "Document name (optional)" field.
    // Returns where the server says it saved it (the order page shows it).
    private static async Task<string> UploadAndReadPathAsync(HttpClient client, string documentName)
    {
        using var response = await UploadAsync(client, "document.pdf", "application/pdf", [0x25, 0x50, 0x44, 0x46], documentName);
        var location = response.Headers.Location?.OriginalString ?? "";
        var uploaded = QueryHelpers.ParseQuery(new Uri(new Uri("https://localhost"), location).Query)["uploaded"];
        Assert.False(string.IsNullOrEmpty(uploaded), location);
        return uploaded.ToString();
    }

    private static async Task<HttpResponseMessage> UploadAsync(HttpClient client, string fileName, string contentType, byte[] bytes,
        string? documentName = null)
    {
        // The form's antiforgery token, taken from the order page as the browser would.
        var page = await client.GetStringAsync($"/orders/{Ch09Module.TrialOrderId}");
        var token = Regex.Match(page, """name="__RequestVerificationToken"[^>]*?value="(?<t>[^"]+)"|value="(?<t>[^"]+)"[^>]*?name="__RequestVerificationToken" """);
        Assert.True(token.Success, "No form with a token on the order page.");

        using var content = new MultipartFormDataContent();
        content.Add(new StringContent(WebUtility.HtmlDecode(token.Groups["t"].Value)), "__RequestVerificationToken");
        var fileContent = new ByteArrayContent(bytes);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        content.Add(fileContent, "file", fileName);
        if (documentName is not null)
            content.Add(new StringContent(documentName), "name");
        var response = await client.PostAsync($"/orders/{Ch09Module.TrialOrderId}/documents", content);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        return response;
    }

    private static async Task<HttpClient> StartTrialAsMarioAsync(RampartFactory factory, string caseSlug, CodeVariant variant)
    {
        var client = factory.CreateBrowserClient();
        var token = await LabLogin.GetAntiforgeryTokenAsync(client);
        using var start = await client.PostAsync("/lab/trial/start", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["Chapter"] = "9",
            ["CaseSlug"] = caseSlug,
            ["Variant"] = variant.ToString(),
        }));
        Assert.Equal(HttpStatusCode.Redirect, start.StatusCode);
        await LabLogin.LoginAsync(client, "mark", SeedData.DemoPassword);
        return client;
    }

    private static void TryDelete(string path)
    {
        try { if (File.Exists(path)) File.Delete(path); } catch { /* pulizia */ }
    }
}
