using System.Data.Common;
using Dapper;
using Rampart.Web.Data;
using Rampart.Web.Domain;

namespace Rampart.Web.Chapters.Ch07.Vulnerable;

// VULNERABLE VERSION. Deliberately insecure code, for the Lab only.
public sealed class OrderService(DbConnectionFactory db) : IOrderService
{
    #region book: order-status-vulnerable
    public async Task ChangeStatusAsync(int orderId, OrderStatus newStatus)
    {
        // STEP 1: open the database connection.
        await using DbConnection connection = await db.OpenAsync();

        // STEP 2: the new status comes from the request and is written as is, without asking
        // which status the order starts from: a shipped order can go back to draft.
        string sql = "UPDATE SalesOrder SET Status = @status WHERE Id = @orderId;";
        int newStatusValue = (int)newStatus;
        object parameters = new { orderId, status = newStatusValue };
        int updatedRows = await connection.ExecuteAsync(sql, parameters);

        // STEP 3: no row updated: the order does not exist.
        if (updatedRows == 0)
        {
            throw new KeyNotFoundException();
        }
    }
    #endregion

    #region book: order-line-vulnerable
    public async Task AddLineAsync(int orderId, int customerId, AddOrderLineRequest request)
    {
        // STEP 1: open the database connection.
        await using DbConnection connection = await db.OpenAsync();

        // STEP 2: read the product from the price list.
        string productSql = "SELECT * FROM Product WHERE Id = @ProductId;";
        Product? product = await connection.QuerySingleOrDefaultAsync<Product>(productSql, request);
        if (product is null)
        {
            throw new KeyNotFoundException();
        }

        // STEP 3: the quantity comes from the request and is not checked:
        // it can be zero, negative or a million.
        int quantity = request.Quantity;
        decimal unitPrice = product.UnitPrice;

        // STEP 4: add the line. Order ownership and Draft status, on the other hand, are checked.
        string insertSql =
            """
            INSERT INTO OrderLine (OrderId, ProductId, Description, Quantity, UnitPrice)
            SELECT @orderId, @productId, @description, @quantity, @unitPrice
             WHERE EXISTS (SELECT 1 FROM SalesOrder
                            WHERE Id = @orderId AND CustomerId = @customerId AND Status = @draft);
            """;
        int draftStatus = (int)OrderStatus.Draft;
        object parameters = new
        {
            orderId, customerId, productId = product.Id, description = product.Name,
            quantity, unitPrice, draft = draftStatus,
        };
        int insertedRows = await connection.ExecuteAsync(insertSql, parameters);

        // STEP 5: no line inserted: the order does not exist, does not belong to the customer or is not a draft.
        if (insertedRows == 0)
        {
            throw new KeyNotFoundException();
        }
    }
    #endregion
}
