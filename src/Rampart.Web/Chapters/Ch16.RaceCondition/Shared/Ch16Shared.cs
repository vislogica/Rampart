using System.Data.Common;
using Dapper;
using Rampart.Web.Data;

namespace Rampart.Web.Chapters.Ch16;

// The plumbing of the two chapter 16 cases, the same for both versions: it is not code shown in the book.
public static class Ch16Shared
{
    // The window between check and write. In reality it is milliseconds; in the Lab 3 seconds,
    // enough time to press the button in two browser tabs. The tests shorten it.
    public static TimeSpan CheckDelay { get; set; } = TimeSpan.FromSeconds(3);

    // A connection that, if the database is busy with another request, waits instead of failing.
    public static async Task<DbConnection> OpenAsync(DbConnectionFactory factory)
    {
        DbConnection connection = await factory.OpenAsync();
        await connection.ExecuteAsync("PRAGMA busy_timeout = 5000;");
        return connection;
    }

    // The coupon discount, as an order line with a negative amount: it shows in the total.
    public static async Task AddDiscountLineAsync(DbConnection connection, string code, int orderId)
    {
        await connection.ExecuteAsync(
            """
            INSERT INTO OrderLine (OrderId, ProductId, Description, Quantity, UnitPrice)
            SELECT @orderId,
                   (SELECT ProductId FROM OrderLine WHERE OrderId = @orderId ORDER BY Id LIMIT 1),
                   'Coupon discount ' || c.Code || ' (' || c.DiscountPercent || '%)', 1,
                   -ROUND((SELECT SUM(Quantity * UnitPrice) FROM OrderLine WHERE OrderId = @orderId AND UnitPrice > 0)
                          * c.DiscountPercent / 100.0, 2)
              FROM Coupon c WHERE c.Code = @code;
            """, new { orderId, code });
    }
}

// The "Apply coupon" form of the portal.
public sealed class CouponForm
{
    public string? Code { get; set; }
}
