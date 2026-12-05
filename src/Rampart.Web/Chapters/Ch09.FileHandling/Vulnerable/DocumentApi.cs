using System.Data.Common;
using Dapper;
using Rampart.Web.Data;
using Microsoft.AspNetCore.Mvc;

namespace Rampart.Web.Chapters.Ch09.Vulnerable;

// VULNERABLE VERSION. Deliberately insecure code, for the Lab only.
// Upload and download of the documents attached to orders, written the wrong way:
// the file name that comes from the user decides where to write and what to read. A name that
// climbs up a folder (with ..) takes the file, or the read, outside the documents folder.
// The dangerous line lives in UnsafeDocumentIO; here there are only the application addresses.
public static class DocumentApi
{
    // Upload: POST /orders/{orderId}/documents
    public static void MapUpload(RouteGroupBuilder group)
    {
        // The attach form of the order page sends the file and, if filled in,
        // the "Document name" field.
        group.MapPost("/orders/{orderId:int}/documents", async (int orderId, IFormFile file, [FromForm] string? name,
            DocumentStore store, DbConnectionFactory factory) =>
        {
            // The document name: the one written in the form or, if empty, the file's.
            string chosenName = string.IsNullOrWhiteSpace(name) ? file.FileName : name;

            // The file is read into memory and saved with the NAME CHOSEN BY THE UPLOADER.
            byte[] content;
            await using (var buffer = new MemoryStream())
            {
                await file.CopyToAsync(buffer);
                content = buffer.ToArray();
            }

            // Here is the mistake: the user's name decides the path (see UnsafeDocumentIO).
            string writtenPath = UnsafeDocumentIO.SaveByName(store, chosenName, content);

            // The document is recorded in the database, keeping the name chosen by the user.
            string uploadedAt = DateTime.UtcNow.ToString("o");
            await using DbConnection connection = await factory.OpenAsync();
            string sql =
                """
                INSERT INTO StoredDocument (OrderId, OriginalName, StoredName, ContentType, Size, UploadedAt)
                VALUES (@orderId, @name, @name, @type, @size, @now);
                SELECT last_insert_rowid();
                """;
            long id = await connection.ExecuteScalarAsync<long>(sql, new
            {
                orderId,
                name = chosenName,
                type = file.ContentType ?? "application/octet-stream",
                size = file.Length,
                now = uploadedAt,
            });

            // Go back to the order. For the Lab the page shows WHERE the file ended up: with a
            // normal name it stays in the documents folder, with a name that climbs up a folder it ends up outside.
            return Results.LocalRedirect($"/orders/{orderId}?uploaded={Uri.EscapeDataString(writtenPath)}");
        });
    }

    // Download: GET /orders/{orderId}/documents/content?name=...
    public static void MapDownload(RouteGroupBuilder group)
    {
        group.MapGet("/orders/{orderId:int}/documents/content", (int orderId, string name, DocumentStore store) =>
        {
            // The name asked for by the user decides which file is read (see UnsafeDocumentIO).
            byte[] content;
            try
            {
                content = UnsafeDocumentIO.ReadByName(store, name);
            }
            catch (IOException)
            {
                return Results.NotFound();
            }

            // The content goes back as is. A name that climbs up a folder makes it read a file
            // that lives outside the documents folder (for example the server configuration).
            return Results.File(content, ContentTypeFor(name));
        });
    }

    // A plausible type from the extension, so the browser shows the text instead of downloading it.
    private static string ContentTypeFor(string name) => Path.GetExtension(name).ToLowerInvariant() switch
    {
        ".txt" => "text/plain; charset=utf-8",
        ".json" => "text/plain; charset=utf-8",
        ".pdf" => "application/pdf",
        ".png" => "image/png",
        ".jpg" or ".jpeg" => "image/jpeg",
        _ => "application/octet-stream",
    };
}
