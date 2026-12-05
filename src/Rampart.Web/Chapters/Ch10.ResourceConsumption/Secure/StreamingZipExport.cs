using System.IO.Compression;

namespace Rampart.Web.Chapters.Ch10.Secure;

// SECURE VERSION (case 10.3).
// An export that builds the whole ZIP archive in memory uses as much memory as the
// exported data: with a large export, a few users together exhaust the server. The
// secure version writes the archive directly to the output stream, one item at a time,
// and puts a limit on the number of items.
public static class StreamingZipExport
{
    public const int MaxEntries = 10_000;

    public sealed record ExportEntry(string Name, string Content);

    #region book: export-secure
    // Writes the ZIP directly to 'output' while reading the items: memory always holds
    // only one item at a time, not the whole archive.
    public static async Task WriteAsync(Stream output, IAsyncEnumerable<ExportEntry> entries, CancellationToken ct)
    {
        // STEP 1: the ZIP archive writes directly to the output stream, not to memory.
        using ZipArchive archive = new ZipArchive(output, ZipArchiveMode.Create, leaveOpen: true);
        int count = 0;

        // STEP 2: read the items one at a time, as they arrive.
        await foreach (ExportEntry item in entries.WithCancellation(ct))
        {
            // STEP 3: stop beyond the maximum number of items.
            count = count + 1;
            bool tooManyEntries = count > MaxEntries;
            if (tooManyEntries)
            {
                throw new InvalidOperationException($"Export too large: over {MaxEntries} items.");
            }

            // STEP 4: write the item into the ZIP; it goes straight to the output stream and the memory
            // is freed before moving to the next one.
            ZipArchiveEntry entry = archive.CreateEntry(item.Name, CompressionLevel.Optimal);
            await using Stream entryStream = entry.Open();
            await using StreamWriter writer = new StreamWriter(entryStream);
            await writer.WriteAsync(item.Content.AsMemory(), ct);
        }
    }
    #endregion
}
