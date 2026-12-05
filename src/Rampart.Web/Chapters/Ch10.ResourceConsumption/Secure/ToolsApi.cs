using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Rampart.Web.Chapters.Ch10.Secure;

// SECURE VERSION. The same addresses as the vulnerable version, protected by the chapter 10
// defenses (check of the declared dimensions, length limit plus timeout, limit on the
// number of items). The line that matters lives in the ImageSizeGuard, SafeTextValidator and
// StreamingZipExport classes; here is the address that uses them.
public static class ToolsApi
{
    // 10.1 Image with huge dimensions: the "Check an image" form of the /documents page.
    public static void MapCheckImage(RouteGroupBuilder group)
    {
        group.MapPost("/documents/check-image", async (IFormFile file) =>
        {
            (int width, int height) = await Ch10Header.ReadPngSizeAsync(file);
            var sw = Stopwatch.StartNew();
            using var header = new MemoryStream();
            await file.CopyToAsync(header);
            header.Position = 0;
            ImageSizeGuard.Result result = ImageSizeGuard.Check(header, file.Length);   // checks, does not allocate
            sw.Stop();
            return Ch10Header.BackTo("/documents", new()
            {
                ["bytes"] = file.Length.ToString(),
                ["width"] = width.ToString(),
                ["height"] = height.ToString(),
                ["check"] = result.ToString(),
                ["ms"] = sw.ElapsedMilliseconds.ToString(),
            });
        });
    }

    // 10.2 Slow regular expression (ReDoS): the "Check a text" form of the /documents page.
    public static void MapValidate(RouteGroupBuilder group)
    {
        group.MapPost("/notes/validate", ([FromForm] string? text) =>
        {
            var sw = Stopwatch.StartNew();
            SafeTextValidator.Outcome outcome = SafeTextValidator.Check(text);   // limit + timeout
            sw.Stop();
            return Ch10Header.BackTo("/documents", new()
            {
                ["chars"] = (text ?? "").Length.ToString(),
                ["result"] = outcome.ToString(),
                ["ms"] = sw.ElapsedMilliseconds.ToString(),
            });
        });
    }

    // 10.3 Export with no limits: the "Export to ZIP" form of the /orders page, GET /orders/export?count=N
    public static void MapExport(RouteGroupBuilder group)
    {
        group.MapGet("/orders/export", async (int count, CancellationToken ct) =>
        {
            var sw = Stopwatch.StartNew();
            await using var output = new MemoryStream();
            try
            {
                await StreamingZipExport.WriteAsync(output, Ch10Header.Entries(count), ct);   // stops at the limit
            }
            catch (InvalidOperationException ex)
            {
                return Ch10Header.BackTo("/orders", new() { ["items"] = count.ToString(), ["error"] = ex.Message });
            }
            sw.Stop();
            return Ch10Header.BackTo("/orders", new()
            {
                ["items"] = count.ToString(),
                ["kb"] = (output.Length / 1024).ToString(),
                ["ms"] = sw.ElapsedMilliseconds.ToString(),
            });
        });
    }
}
