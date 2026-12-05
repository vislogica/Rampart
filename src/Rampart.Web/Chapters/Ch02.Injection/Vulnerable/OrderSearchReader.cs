using System.Data.Common;
using System.Security.Claims;
using Dapper;
using Rampart.Web.Auth;
using Rampart.Web.Data;
using Rampart.Web.Domain;

namespace Rampart.Web.Chapters.Ch02.Vulnerable;

// VULNERABLE VERSION. Deliberately insecure code, for the Lab only.
// Searches orders by number on the portal page /portal?search=...
public sealed class OrderSearchReader(DbConnectionFactory factory)
{
    #region book: sql-injection-vulnerable
    // Case 2.1. The search term is joined to the query text: the database reads what the customer
    // types as a command, not as plain data to search for.
    public async Task<IReadOnlyList<Order>> SearchAsync(string term, ClaimsPrincipal user)
    {
        // STEP 1: read the customer from the signed-in user, as in chapter 1.
        int? customerId = user.GetCustomerId();
        if (customerId is null)
        {
            return [];
        }

        // STEP 2: build the query text by concatenating the term typed by the customer.
        // If term is  zzz' OR '1'='1' --  the condition becomes:
        // WHERE o.CustomerId = @customerId AND o.Number LIKE '%zzz' OR '1'='1' -- %';
        // AND is evaluated before OR: it is enough that '1'='1' is true, and anyone's order comes back.
        string sql = Ch02Shared.OrderSelect +
                     $" WHERE o.CustomerId = @customerId AND o.Number LIKE '%{term}%';";
        object parameters = new { customerId };

        // STEP 3: run the query exactly as it was built.
        await using DbConnection connection = await factory.OpenAsync();
        IEnumerable<Order> rows = await connection.QueryAsync<Order>(sql, parameters);

        // STEP 4: return the orders found.
        List<Order> orders = rows.ToList();
        return orders;
    }
    #endregion
}
