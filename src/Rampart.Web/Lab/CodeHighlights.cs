using System.Text.Json;

namespace Rampart.Web.Lab;

// The lines to highlight in red (vulnerable) or green (secure) for each code region.
// They are the same as in the book: Highlights.json carries the chapters' "highlight=" markers.
// A line is highlighted if it contains one of the fragments listed for its region.
public static class CodeHighlights
{
    private static readonly Lazy<IReadOnlyDictionary<string, string[]>> All = new(Load);

    public static IReadOnlyList<string> For(CodeLocation location) =>
        All.Value.TryGetValue($"{location.File}#{location.Region}", out var fragments) ? fragments : [];

    public static bool IsHighlighted(string line, IReadOnlyList<string> fragments) =>
        fragments.Any(f => line.Contains(f, StringComparison.Ordinal));

    private static IReadOnlyDictionary<string, string[]> Load()
    {
        using var stream = typeof(CodeHighlights).Assembly.GetManifestResourceStream("Rampart.Highlights.json");
        return stream is null ? new Dictionary<string, string[]>()
            : JsonSerializer.Deserialize<Dictionary<string, string[]>>(stream) ?? [];
    }
}
