using System.Data.Common;
using Dapper;

namespace Rampart.Web.Chapters.Ch16.Secure;

// SECURE VERSION.
public static class RaceApi
{
    #region book: coupon-secure
    // Case 16.1. Check and update in a single statement: it is marked used only if it was not
    // already. The database guarantees that only one request changes the row; the rows are counted.
    public static async Task<bool> RedeemCouponAsync(DbConnection connection, string code, int orderId)
    {
        // STEP 1: the same slow check as the vulnerable version: the window is still there.
        await Task.Delay(Ch16Shared.CheckDelay);

        // STEP 2: a single statement checks and updates: "AND IsUsed = 0" makes the row
        // change only if the coupon is still free. The database runs it atomically.
        string sql =
            """
            UPDATE Coupon SET IsUsed = 1, UsedByOrderId = @orderId
             WHERE Code = @code AND IsUsed = 0;
            """;
        object parameters = new { code, orderId };
        int changedRows = await connection.ExecuteAsync(sql, parameters);

        // STEP 3: count the changed rows. When two requests arrive at the same time, only one finds
        // the coupon free and changes the row; the other changes zero rows and is rejected.
        bool couponRedeemed = changedRows == 1;
        return couponRedeemed;
    }
    #endregion

    #region book: double-invoice-secure
    // Case 16.2. The insert happens only if no invoice already exists for the order: check
    // and write in a single statement, which the database runs atomically.
    public static async Task<bool> CreateInvoiceAsync(DbConnection connection, int orderId)
    {
        // STEP 1: the same slow preparation as the vulnerable version.
        await Task.Delay(Ch16Shared.CheckDelay);

        // STEP 2: a single statement inserts the invoice only if the order does not already have one.
        string sql =
            """
            INSERT INTO Invoice (CustomerId, OrderId, Year, Status, Total)
            SELECT o.CustomerId, o.Id, 2026, 0, 0 FROM SalesOrder o
             WHERE o.Id = @orderId AND NOT EXISTS (SELECT 1 FROM Invoice WHERE OrderId = @orderId);
            """;
        object parameters = new { orderId };
        int insertedRows = await connection.ExecuteAsync(sql, parameters);

        // STEP 3: zero inserted rows means the invoice was already there.
        bool invoiceCreated = insertedRows == 1;
        return invoiceCreated;
    }
    #endregion
}
