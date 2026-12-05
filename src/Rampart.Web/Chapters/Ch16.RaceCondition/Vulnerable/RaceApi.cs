using System.Data.Common;
using Dapper;

namespace Rampart.Web.Chapters.Ch16.Vulnerable;

// VULNERABLE VERSION. Deliberately insecure code, for the Lab only.
// Called by the "Apply coupon" (portal) and "Create invoice" (order page) buttons.
public static class RaceApi
{
    #region book: coupon-vulnerable
    // Case 16.1. First it checks that the coupon is not used, then it marks it used. Between the two
    // moments time passes: two almost simultaneous requests both find it free.
    public static async Task<bool> RedeemCouponAsync(DbConnection connection, string code, int orderId)
    {
        // STEP 1: check whether the coupon has already been used.
        string readSql = "SELECT IsUsed FROM Coupon WHERE Code = @code;";
        object readParameters = new { code };
        bool alreadyUsed = await connection.ExecuteScalarAsync<bool>(readSql, readParameters);
        if (alreadyUsed)
        {
            return false;
        }

        // STEP 2: time passes between the check and the update: here the coupon is verified
        // with the network that issued it. In reality it is milliseconds; in the Lab the
        // window lasts 3 seconds, so you can open it by hand with two browser tabs.
        await Task.Delay(Ch16Shared.CheckDelay);

        // STEP 3: mark the coupon as used. If two requests got past STEP 1,
        // both do it: the coupon counts twice.
        string updateSql = "UPDATE Coupon SET IsUsed = 1, UsedByOrderId = @orderId WHERE Code = @code;";
        object updateParameters = new { code, orderId };
        await connection.ExecuteAsync(updateSql, updateParameters);
        return true;
    }
    #endregion

    #region book: double-invoice-vulnerable
    // Case 16.2. It checks that the order does not already have an invoice, then creates it. Two
    // requests together do not find the invoice and both create it.
    public static async Task<bool> CreateInvoiceAsync(DbConnection connection, int orderId)
    {
        // STEP 1: check whether the order already has an invoice.
        string readSql = "SELECT EXISTS(SELECT 1 FROM Invoice WHERE OrderId = @orderId);";
        object readParameters = new { orderId };
        bool invoiceExists = await connection.ExecuteScalarAsync<bool>(readSql, readParameters);
        if (invoiceExists)
        {
            return false;
        }

        // STEP 2: the same time window as case 16.1 (here preparing the invoice).
        await Task.Delay(Ch16Shared.CheckDelay);

        // STEP 3: create the invoice. Two requests together create two.
        string insertSql =
            """
            INSERT INTO Invoice (CustomerId, OrderId, Year, Status, Total)
            SELECT CustomerId, Id, 2026, 0, 0 FROM SalesOrder WHERE Id = @orderId;
            """;
        object insertParameters = new { orderId };
        await connection.ExecuteAsync(insertSql, insertParameters);
        return true;
    }
    #endregion
}
