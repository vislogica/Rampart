using System.IO.Compression;
using Rampart.Web.Chapters.Ch10.Secure;

namespace Rampart.Web.Chapters.Ch10.Vulnerable;

// VULNERABLE VERSION. Deliberately insecure code, for the Lab only.
public static class UnboundedExport
{
    #region book: export-vulnerable
    // The ZIP archive is built entirely in memory, with no limit on the number of items: a large
    // export (or many together) uses as much memory as the exported data.
    public static async Task<long> ExportAllInMemory(IAsyncEnumerable<StreamingZipExport.ExportEntry> entries, CancellationToken ct)
    {
        // STEP 1: the whole archive is built inside a MemoryStream, that is, all in RAM.
        using MemoryStream memory = new MemoryStream();

        using (ZipArchive archive = new ZipArchive(memory, ZipArchiveMode.Create, leaveOpen: true))
        {
            // STEP 2: add every item, with no maximum number.
            await foreach (StreamingZipExport.ExportEntry item in entries.WithCancellation(ct))
            {
                ZipArchiveEntry entry = archive.CreateEntry(item.Name, CompressionLevel.Optimal);
                await using Stream entryStream = entry.Open();
                await using StreamWriter writer = new StreamWriter(entryStream);
                await writer.WriteAsync(item.Content);
            }
        }

        // STEP 3: the memory used is as large as the whole archive.
        long sizeInMemory = memory.Length;
        return sizeInMemory;
    }
    #endregion
}
