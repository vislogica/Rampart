using System.Data.Common;
using Dapper;
using Rampart.Web.Data;
using Microsoft.AspNetCore.Mvc;

namespace Rampart.Web.Chapters.Ch09.Secure;

// SECURE VERSION.
// Upload and download of the documents attached to orders, written the safe way:
// the file name that comes from the user never decides where to write or what to read.
public static class DocumentApi
{
    // The accepted extensions: a list of what is allowed (allow list), not of what is forbidden.
    private static readonly HashSet<string> AllowedExtensions =
        new(StringComparer.OrdinalIgnoreCase) { ".pdf", ".png", ".jpg", ".jpeg" };

    // The accepted declared types, paired with the extension.
    private static readonly Dictionary<string, string> AllowedTypes =
        new(StringComparer.OrdinalIgnoreCase)
        {
            [".pdf"] = "application/pdf",
            [".png"] = "image/png",
            [".jpg"] = "image/jpeg",
            [".jpeg"] = "image/jpeg",
        };

    private const long MaxSize = 5 * 1024 * 1024;   // 5 MB

    // A saved document, as read from the database.
    private sealed record StoredDocumentRow(string StoredName, string OriginalName, string ContentType);

    // A rejected upload: go back to the order with the reason.
    private static IResult Refused(int orderId, string reason) =>
        Results.LocalRedirect($"/orders/{orderId}?error={Uri.EscapeDataString(reason)}");

    // Upload: POST /orders/{orderId}/documents
    public static void MapUpload(RouteGroupBuilder group)
    {
        #region book: save-file-secure
        // The received file is saved with a name chosen by the server, not by the user.
        group.MapPost("/orders/{orderId:int}/documents", async (int orderId, IFormFile file, [FromForm] string? name,
            DocumentStore store, DbConnectionFactory factory) =>
        {
            // STEP 1: the file must be neither empty nor too large.
            bool sizeIsValid = file.Length > 0 && file.Length <= MaxSize;
            if (!sizeIsValid)
            {
                return Refused(orderId, $"The file must be between 1 byte and {MaxSize / (1024 * 1024)} MB.");
            }

            // STEP 2: from the original name keep only the extension, and only if it is among the
            // allowed ones and matches the declared type.
            string extension = Path.GetExtension(file.FileName);
            bool extensionIsAllowed = AllowedExtensions.Contains(extension);
            if (!extensionIsAllowed)
            {
                return Refused(orderId, "File type not allowed. PDF, PNG and JPG are accepted.");
            }
            string expectedType = AllowedTypes[extension];
            bool typeMatches = string.Equals(expectedType, file.ContentType, StringComparison.OrdinalIgnoreCase);
            if (!typeMatches)
            {
                return Refused(orderId, "File type not allowed. PDF, PNG and JPG are accepted.");
            }

            // STEP 3: the name the file is saved with on disk is a GUID: it contains nothing
            // that comes from the user, so it cannot point outside the documents folder.
            string storedName = $"{Guid.NewGuid():N}{extension}";
            string fullPath = store.PathFor(storedName);

            // STEP 4: write the file to disk.
            await using (FileStream stream = File.Create(fullPath))
            {
                await file.CopyToAsync(stream);
            }

            // STEP 5: the database keeps the name chosen by the user (only to show it) and the name on disk.
            string chosenName = string.IsNullOrWhiteSpace(name) ? file.FileName : name;
            string originalName = Path.GetFileName(chosenName);      // never used to read or write
            string uploadedAt = DateTime.UtcNow.ToString("o");
            await using DbConnection connection = await factory.OpenAsync();
            string sql =
                """
                INSERT INTO StoredDocument (OrderId, OriginalName, StoredName, ContentType, Size, UploadedAt)
                VALUES (@orderId, @original, @stored, @type, @size, @now);
                SELECT last_insert_rowid();
                """;
            object parameters = new
            {
                orderId,
                original = originalName,
                stored = storedName,
                type = expectedType,
                size = file.Length,
                now = uploadedAt,
            };
            long id = await connection.ExecuteScalarAsync<long>(sql, parameters);

            // STEP 6: go back to the order; for the Lab the page shows where it was saved.
            IResult response = Results.LocalRedirect($"/orders/{orderId}?uploaded={Uri.EscapeDataString(fullPath)}");
            return response;
        });
        #endregion
    }

    // Download: GET /orders/{orderId}/documents/content?name=...
    public static void MapDownload(RouteGroupBuilder group)
    {
        #region book: download-file-secure
        // The document is looked up among the order's documents by the shown name, then read from the saved
        // name (a GUID). What the user types never reaches File.ReadAllBytes.
        group.MapGet("/orders/{orderId:int}/documents/content", async (int orderId, string name,
            DocumentStore store, DbConnectionFactory factory) =>
        {
            // STEP 1: look in the database for a document OF THIS ORDER with that shown name.
            await using DbConnection connection = await factory.OpenAsync();
            string sql =
                """
                SELECT StoredName, OriginalName, ContentType FROM StoredDocument
                WHERE OrderId = @orderId AND OriginalName = @name;
                """;
            StoredDocumentRow? document =
                await connection.QuerySingleOrDefaultAsync<StoredDocumentRow>(sql, new { orderId, name });

            // STEP 2: if it is not among the order's documents, nothing is read from disk.
            if (document is null)
            {
                return Results.Text("Document not found.", "text/plain; charset=utf-8", null, StatusCodes.Status404NotFound);
            }

            // STEP 3: the path is derived from the saved name (the GUID), going through the PathFor check.
            string fullPath = store.PathFor(document.StoredName);
            if (!File.Exists(fullPath))
            {
                return Results.Text("Document not found.", "text/plain; charset=utf-8", null, StatusCodes.Status404NotFound);
            }

            // STEP 4: return the file, shown inside the page (not as an attachment to download),
            // so the requested name stays visible in the address bar.
            IResult response = Results.File(fullPath, document.ContentType);
            return response;
        });
        #endregion
    }
}
