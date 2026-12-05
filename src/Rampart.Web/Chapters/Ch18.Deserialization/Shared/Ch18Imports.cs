using Dapper;
using Rampart.Web.Data;

namespace Rampart.Web.Chapters.Ch18;

// The plumbing of the two chapter 18 imports, the same in both versions: it is not code
// shown in the book. It reads the uploaded file, saves the imported customer, goes back to the page.
public sealed class Ch18Imports(DbConnectionFactory factory)
{
    public static async Task<string> ReadAsync(IFormFile file)
    {
        using StreamReader reader = new StreamReader(file.OpenReadStream());
        return await reader.ReadToEndAsync();
    }

    // The imported customer goes into the customer records: the name is whatever was read from the file.
    public async Task<IResult> AddCustomerAsync(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return Refused("/customers", "The file has no customer name.");
        await using var db = await factory.OpenAsync();
        await db.ExecuteAsync(
            "INSERT INTO Customer (Name, TaxId, Email, Address, BankAccount) VALUES (@name, '', '', '', '');",
            new { name = name.Trim() });
        return Results.LocalRedirect("/customers?imported=1");
    }

    // Goes back to the Orders page saying which class reading the file built. If it is the
    // attacker's class, also what its constructor found out and the file it left behind.
    public static IResult ShowImported(object? result)
    {
        string query = $"imported={Uri.EscapeDataString(result?.GetType().FullName ?? "")}";
        if (result is Vulnerable.DangerousType && Vulnerable.DangerousType.LastReport is { } report)
        {
            query += $"&computer={Uri.EscapeDataString(report.Computer)}&user={Uri.EscapeDataString(report.User)}" +
                     $"&folder={Uri.EscapeDataString(report.Folder)}&file={Uri.EscapeDataString(report.EvidencePath)}";
        }
        return Results.LocalRedirect($"/orders?{query}");
    }

    public static IResult Refused(string page, string reason) =>
        Results.LocalRedirect($"{page}?import-error={Uri.EscapeDataString(reason)}");
}
