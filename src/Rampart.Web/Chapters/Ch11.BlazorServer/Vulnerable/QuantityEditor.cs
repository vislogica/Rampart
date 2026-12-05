using System.Data.Common;
using Dapper;
using Rampart.Web.Data;
using Microsoft.JSInterop;

namespace Rampart.Web.Chapters.Ch11.Vulnerable;

// VULNERABLE VERSION. Deliberately insecure code, for the Lab only.
// Customer portal: the quantity slider is a JavaScript component. When the customer
// moves it, the JavaScript calls SetQuantity on the object the page handed it.

#region book: quantity-vulnerable
// The page hands it to JavaScript with DotNetObjectReference.Create(editor).
public sealed class QuantityEditor(DbConnectionFactory factory)
{
    [JSInvokable]
    public async Task SetQuantity(int lineId, int quantity)
    {
        // The page shows only the lines of the customer's draft orders and the slider goes
        // from 1 to 99: the method trusts that. But from the browser console it can be called with
        // any line and any quantity, for example SetQuantity(9, 600).

        // STEP 1: open the database connection.
        await using DbConnection connection = await factory.OpenAsync();

        // STEP 2: update the given line, without checking whose it is or the quantity.
        string sql = "UPDATE OrderLine SET Quantity = @quantity WHERE Id = @lineId;";
        object parameters = new { lineId, quantity };
        await connection.ExecuteAsync(sql, parameters);
    }
}
#endregion
