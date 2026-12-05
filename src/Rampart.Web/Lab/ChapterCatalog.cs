namespace Rampart.Web.Lab;

// The 18 chapters on vulnerabilities, in the same order as the book.
public static class ChapterCatalog
{
    public sealed record ChapterInfo(int Number, string Title);

    public static readonly IReadOnlyList<ChapterInfo> All =
    [
        new(1, "Access control"),
        new(2, "Injection"),
        new(3, "Authentication and sessions"),
        new(4, "Configuration and security headers"),
        new(5, "Vulnerable components and supply chain"),
        new(6, "Secrets and Data Protection keys"),
        new(7, "Business logic and insecure design"),
        new(8, "Mass assignment and overposting"),
        new(9, "Upload, download and path traversal"),
        new(10, "Resource consumption and denial of service"),
        new(11, "Blazor Server specifics"),
        new(12, "Weak cryptography"),
        new(13, "Error and exception handling"),
        new(14, "Logging and monitoring"),
        new(15, "Open redirect and Host header"),
        new(16, "Race conditions"),
        new(17, "Risks of AI-powered apps"),
        new(18, "Insecure deserialization and XXE"),
    ];

    public static string Slug(int chapter) => $"ch{chapter:00}";

    public static ChapterInfo? FindBySlug(string slug) =>
        All.FirstOrDefault(c => string.Equals(Slug(c.Number), slug, StringComparison.OrdinalIgnoreCase));
}
