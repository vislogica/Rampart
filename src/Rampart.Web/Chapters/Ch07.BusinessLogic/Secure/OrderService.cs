using System.Data.Common;
using Dapper;
using Rampart.Web.Data;
using Rampart.Web.Domain;

namespace Rampart.Web.Chapters.Ch07.Secure;

// SECURE VERSION.
public sealed class OrderService(DbConnectionFactory db) : IOrderService
{
    public const int MaxQuantity = 1000;

    #region book: order-status-secure
    public async Task ChangeStatusAsync(int orderId, OrderStatus newStatus)
    {
        // STEP 1: open the database connection.
        await using DbConnection connection = await db.OpenAsync();

        // STEP 2: read the current status of the order.
        string readSql = "SELECT Status FROM SalesOrder WHERE Id = @orderId;";
        object readParameters = new { orderId };
        OrderStatus? currentStatus = await connection.QuerySingleOrDefaultAsync<OrderStatus?>(readSql, readParameters);
        if (currentStatus is null)
        {
            throw new KeyNotFoundException();
        }

        // STEP 3: the requested change must be among those allowed by the state machine.
        bool moveIsAllowed = OrderWorkflow.CanMove(currentStatus.Value, newStatus);
        if (!moveIsAllowed)
        {
            string fromText = Components.Labels.Order(currentStatus.Value).Text;
            string toText = Components.Labels.Order(newStatus).Text;
            throw new BusinessRuleException($"Change not allowed: from \"{fromText}\" to \"{toText}\".");
        }

        // STEP 4: write the new status. "AND Status = @current": if a colleague changed the
        // status in the meantime, nothing is updated.
        string updateSql = "UPDATE SalesOrder SET Status = @status WHERE Id = @orderId AND Status = @current;";
        int newStatusValue = (int)newStatus;
        int currentStatusValue = (int)currentStatus.Value;
        object updateParameters = new { orderId, status = newStatusValue, current = currentStatusValue };
        int updatedRows = await connection.ExecuteAsync(updateSql, updateParameters);

        // STEP 5: no row updated: the status changed between the read and the write.
        if (updatedRows == 0)
        {
            throw new BusinessRuleException("The order status changed in the meantime: reload the page.");
        }
    }
    #endregion

    #region book: order-line-secure
    public async Task AddLineAsync(int orderId, int customerId, AddOrderLineRequest request)
    {
        // STEP 1: the quantity must make business sense: at least 1, and no more than
        // what is really sold.
        int quantity = request.Quantity;
        bool quantityIsValid = quantity >= 1 && quantity <= MaxQuantity;
        if (!quantityIsValid)
        {
            throw new BusinessRuleException($"The quantity must be between 1 and {MaxQuantity}.", StatusCodes.Status400BadRequest);
        }

        // STEP 2: open the connection and read the product from the price list.
        await using DbConnection connection = await db.OpenAsync();
        string productSql = "SELECT * FROM Product WHERE Id = @ProductId;";
        Product? product = await connection.QuerySingleOrDefaultAsync<Product>(productSql, request);
        if (product is null)
        {
            throw new KeyNotFoundException();
        }

        // STEP 3: the price is taken from the price list, never from the request.
        decimal unitPrice = product.UnitPrice;

        // STEP 4: add the line, only if the order belongs to the customer and is still a draft.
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
