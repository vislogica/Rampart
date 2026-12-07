using System.Data.Common;
using System.Security.Claims;
using Dapper;
using Rampart.Web.Auth;
using Rampart.Web.Data;
using Rampart.Web.Domain;

namespace Rampart.Web.Chapters.Ch02.Secure;

// SECURE VERSION.
// Searches orders by number on the portal page /portal?search=...
public sealed class OrderSearchReader(DbConnectionFactory factory)
{
    #region book: sql-injection-secure
    // Case 2.1. The term is a parameter (@pattern): the database always treats it as data to
    // search for, never as a command. The query text does not change with what the customer types.
    public async Task<IReadOnlyList<Order>> SearchAsync(string term, ClaimsPrincipal user)
    {
        // STEP 1: read the customer from the signed-in user, as in chapter 1.
        int? customerId = user.GetCustomerId();
        if (customerId is null)
        {
            return [];
        }

        // STEP 2: the query text is fixed. In place of the term there is the @pattern placeholder.
        string sql = Ch02Shared.OrderSelect +
                     " WHERE o.CustomerId = @customerId AND o.Number LIKE @pattern;";

        // STEP 3: the value to search for is prepared separately, with the % wildcards for a "contains" search.
        string pattern = $"%{term}%";
        object parameters = new { customerId, pattern };

        // STEP 4: query and value travel separately: the database treats pattern only as data.
        await using DbConnection connection = await factory.OpenAsync();
        IEnumerable<Order> rows = await connection.QueryAsync<Order>(sql, parameters);

        // STEP 5: return the orders found.
        List<Order> orders = rows.ToList();
        return orders;
    }
    #endregion
}
