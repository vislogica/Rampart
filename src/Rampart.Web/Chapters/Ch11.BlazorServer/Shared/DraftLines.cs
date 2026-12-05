using System.Data.Common;
using Dapper;
using Rampart.Web.Data;
using Rampart.Web.Domain;

namespace Rampart.Web.Chapters.Ch11;

// A line of a draft order, as the quantities page shows it (case 11.2).
public sealed record DraftLine(long Id, string OrderNumber, string CustomerName, string Description, long Quantity);

public static class DraftLines
{
    private const string Select =
        """
        SELECT l.Id, o.Number AS OrderNumber, c.Name AS CustomerName, l.Description, l.Quantity
          FROM OrderLine l
          JOIN SalesOrder o ON o.Id = l.OrderId
          JOIN Customer c ON c.Id = o.CustomerId
        """;

    // The lines the page shows the customer: only their draft orders.
    public static async Task<List<DraftLine>> ForCustomerAsync(DbConnectionFactory factory, int customerId)
    {
        // STEP 1: open the database connection.
        await using DbConnection connection = await factory.OpenAsync();

        // STEP 2: read the lines of the customer's draft orders.
        string sql = Select + " WHERE o.CustomerId = @customerId AND o.Status = @draft ORDER BY l.Id;";
        int draftStatus = (int)OrderStatus.Draft;
        object parameters = new { customerId, draft = draftStatus };
        IEnumerable<DraftLine> rows = await connection.QueryAsync<DraftLine>(sql, parameters);

        // STEP 3: turn the result into a list.
        List<DraftLine> lines = rows.ToList();
        return lines;
    }

    // Lines chosen by number, for the Lab log.
    public static async Task<List<DraftLine>> ByIdAsync(DbConnectionFactory factory, params long[] ids)
    {
        // STEP 1: open the database connection.
        await using DbConnection connection = await factory.OpenAsync();

        // STEP 2: read the lines with the given numbers.
        string sql = Select + " WHERE l.Id IN @ids ORDER BY l.Id;";
        object parameters = new { ids };
        IEnumerable<DraftLine> rows = await connection.QueryAsync<DraftLine>(sql, parameters);

        // STEP 3: turn the result into a list.
        List<DraftLine> lines = rows.ToList();
        return lines;
    }
}
