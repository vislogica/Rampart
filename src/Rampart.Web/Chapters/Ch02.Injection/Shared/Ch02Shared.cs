using System.Data.Common;
using Dapper;
using Rampart.Web.Data;

namespace Rampart.Web.Chapters.Ch02;

// Data and reads shared by the two chapter 2 cases.
public static class Ch02Shared
{
    // The start of the orders query: the two versions of case 2.1 add the WHERE condition.
    public const string OrderSelect =
        """
        SELECT o.Id, o.Number, o.CustomerId, c.Name AS CustomerName, o.OrderDate, o.Status, o.Notes,
               COALESCE((SELECT SUM(l.Quantity * l.UnitPrice) FROM OrderLine l WHERE l.OrderId = o.Id), 0) AS Total
          FROM SalesOrder o JOIN Customer c ON c.Id = o.CustomerId
        """;

    // The note of an order: text written by the customer, so untrusted.
    public static async Task<string> OrderNoteAsync(DbConnectionFactory factory, int orderId)
    {
        // STEP 1: open the database connection.
        await using DbConnection connection = await factory.OpenAsync();

        // STEP 2: read the order note (null if the order has no note).
        string sql = "SELECT Notes FROM SalesOrder WHERE Id = @orderId;";
        object parameters = new { orderId };
        string? note = await connection.ExecuteScalarAsync<string?>(sql, parameters);

        // STEP 3: a missing note becomes an empty string.
        if (note is null)
        {
            return "";
        }
        return note;
    }
}
