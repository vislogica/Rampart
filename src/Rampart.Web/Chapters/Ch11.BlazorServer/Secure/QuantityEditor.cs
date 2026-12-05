using System.Data.Common;
using Dapper;
using Rampart.Web.Data;
using Rampart.Web.Domain;
using Microsoft.JSInterop;

namespace Rampart.Web.Chapters.Ch11.Secure;

// SECURE VERSION.

#region book: quantity-secure
// The customer is fixed at creation, on the server, reading it from the signed-in user.
public sealed class QuantityEditor(DbConnectionFactory factory, int customerId)
{
    public const int MaxQuantity = 99;

    [JSInvokable]
    public async Task<bool> SetQuantity(int lineId, int quantity)
    {
        // STEP 1: the arguments come from the browser: they are checked like those of an API.
        bool quantityIsValid = quantity >= 1 && quantity <= MaxQuantity;
        if (!quantityIsValid)
        {
            return false;
        }

        // STEP 2: update the line only if it belongs to a draft order of this
        // circuit's customer. The customer does not come from the browser: it is the one fixed at creation.
        await using DbConnection connection = await factory.OpenAsync();
        string sql =
            """
            UPDATE OrderLine SET Quantity = @quantity
             WHERE Id = @lineId
               AND OrderId IN (SELECT Id FROM SalesOrder WHERE CustomerId = @customerId AND Status = @draft);
            """;
        int draftStatus = (int)OrderStatus.Draft;
        object parameters = new { lineId, quantity, customerId, draft = draftStatus };
        int changedRows = await connection.ExecuteAsync(sql, parameters);

        // STEP 3: one changed line means the request was legitimate.
        bool changed = changedRows == 1;
        return changed;
    }
}
#endregion
