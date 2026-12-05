using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Rampart.Web.Chapters.Ch10.Vulnerable;

// VULNERABLE VERSION. The real addresses used by the three chapter 10 cases, in the version
// with no defenses. The dangerous line of each case lives in the helper classes (UnboundedImage,
// SlowRegex, UnboundedExport); here there are only the addresses and the measured effect, which
// goes back to the page in the address so the reader can see it.
public static class ToolsApi
{
    // 10.1 Image with huge dimensions: the "Check an image" form of the /documents page.
    public static void MapCheckImage(RouteGroupBuilder group)
    {
        group.MapPost("/documents/check-image", async (IFormFile file) =>
        {
            (int width, int height) = await Ch10Header.ReadPngSizeAsync(file);
            var sw = Stopwatch.StartNew();
            long bytes = UnboundedImage.AllocateBitmap(width, height);   // allocates without checking
            sw.Stop();
            return Ch10Header.BackTo("/documents", new()
            {
                ["bytes"] = file.Length.ToString(),
                ["width"] = width.ToString(),
                ["height"] = height.ToString(),
                ["mb"] = (bytes / (1024 * 1024)).ToString(),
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
            bool matches = SlowRegex.IsMatch(text ?? "");   // no time limit
            sw.Stop();
            return Ch10Header.BackTo("/documents", new()
            {
                ["chars"] = (text ?? "").Length.ToString(),
                ["result"] = matches ? "Valid" : "NotValid",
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
            long size = await UnboundedExport.ExportAllInMemory(Ch10Header.Entries(count), ct);   // all in memory
            sw.Stop();
            return Ch10Header.BackTo("/orders", new()
            {
                ["items"] = count.ToString(),
                ["kb"] = (size / 1024).ToString(),
                ["ms"] = sw.ElapsedMilliseconds.ToString(),
            });
        });
    }
}
