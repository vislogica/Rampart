using System.Data.Common;
using Dapper;
using Rampart.Web.Auth;
using Rampart.Web.Lab;

namespace Rampart.Web.Chapters.Ch09;

// Chapter 9 — Upload, download and path traversal.
// The addresses are the application's real ones, registered once per version:
//   POST /orders/{orderId}/documents            upload     (case 9.1)
//   GET  /orders/{orderId}/documents/content    download   (case 9.2)
// The version chosen by the trial cookie answers; outside a trial, the secure one.
// Case 9.1 (upload) is tried from the "Attached documents" form of the order page;
// 9.2 (download) from the address bar.
public sealed class Ch09Module : ILabChapterModule
{
    public int Chapter => 9;

    // The order and the document the 9.2 trial starts from.
    public const int TrialOrderId = 5;                       // ORD-2026-0105
    // An image (not a PDF): the browser shows it inside the tab, with the address in the bar,
    // regardless of the PDF setting. That way the reader sees ?name=... and can change it.
    public const string DemoDocumentName = "sample-invoice.png";

    // A valid 1x1 pixel PNG (base64): enough to show the address in the bar.
    private const string DemoPngBase64 =
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAAC0lEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==";

    // The FAKE confidential file the Lab puts next to the documents folder:
    // it only exists to show that a name with ".." reads a file out of place. It is not a real secret.
    public const string SecretFileName = "fake-service-keys.txt";
    private const string SecretContent =
        "FAKE-SECRET (created by the Lab, it is not a real key)\n" +
        "ServiceApiKey=sk_fake_000000000000000000000000\n" +
        "DbPassword=fake-database-password\n";

    public void AddServices(IServiceCollection services)
    {
        services.AddSingleton<DocumentStore>();
        services.AddSingleton<ILabCase, Scenarios.UploadPathTraversalCase>();
        services.AddSingleton<ILabCase, Scenarios.DownloadPathTraversalCase>();
    }

    public void MapEndpoints(IEndpointRouteBuilder app)
    {
        // 9.1 Upload: the same address, one version for each behavior.
        Vulnerable.DocumentApi.MapUpload(app.MapTrialVariant(Chapter, "upload-path-traversal", CodeVariant.Vulnerable)
            .MapGroup("").RequireAuthorization(Policies.Staff));
        Secure.DocumentApi.MapUpload(app.MapTrialVariant(Chapter, "upload-path-traversal", CodeVariant.Secure)
            .MapGroup("").RequireAuthorization(Policies.Staff));

        // 9.2 Download.
        Vulnerable.DocumentApi.MapDownload(app.MapTrialVariant(Chapter, "download-path-traversal", CodeVariant.Vulnerable)
            .MapGroup("").RequireAuthorization(Policies.Staff));
        Secure.DocumentApi.MapDownload(app.MapTrialVariant(Chapter, "download-path-traversal", CodeVariant.Secure)
            .MapGroup("").RequireAuthorization(Policies.Staff));
    }

    // Running on every database reset (startup and every "Start the trial"/"I did the trial"), it prepares the
    // files on disk: it removes the file that escaped the folder in a previous trial, puts back the
    // order's sample document and the fake confidential file to read in 9.2.
    public async Task InitializeDatabaseAsync(DbConnection db, DbTransaction tx, CancellationToken ct)
    {
        string root = DocumentStore.RootFor(db.ConnectionString);
        string dataFolder = Path.GetDirectoryName(root)!;
        Directory.CreateDirectory(root);

        // STEP 1: remove any file that escaped the folder in a 9.1 trial.
        TryDelete(Path.Combine(dataFolder, "outside-documents.pdf"));

        // STEP 2: the order's sample document, saved with a name chosen by the server (GUID).
        string storedName = $"{Guid.NewGuid():N}.png";
        byte[] demo = Convert.FromBase64String(DemoPngBase64);
        await File.WriteAllBytesAsync(Path.Combine(root, storedName), demo, ct);
        await db.ExecuteAsync(
            """
            INSERT INTO StoredDocument (OrderId, OriginalName, StoredName, ContentType, Size, UploadedAt)
            VALUES (@order, @original, @stored, 'image/png', @size, @now);
            """,
            new { order = TrialOrderId, original = DemoDocumentName, stored = storedName, size = demo.Length, now = DateTime.UtcNow.ToString("o") },
            transaction: tx);

        // STEP 3: the fake confidential file, next to the documents folder (one level up).
        await File.WriteAllTextAsync(Path.Combine(dataFolder, SecretFileName), SecretContent, ct);
    }

    private static void TryDelete(string path)
    {
        try { if (File.Exists(path)) File.Delete(path); } catch { /* pulizia a meglio sforzo */ }
    }
}
