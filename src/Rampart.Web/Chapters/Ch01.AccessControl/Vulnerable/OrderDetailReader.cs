using System.Security.Claims;
using Rampart.Web.Data;

namespace Rampart.Web.Chapters.Ch01.Vulnerable;

// VULNERABLE VERSION. Deliberately insecure code, for the Lab only.
// Reads the order shown by the portal page /portal/orders/{number}.
public sealed class OrderDetailReader(DbConnectionFactory factory)
{
    #region book: idor-vulnerable
    // Case 1.1. The order is read by number, without checking that it belongs to the signed-in customer:
    // by changing the number in the address, a customer reads another customer's order.
    public async Task<OrderDetail?> ReadAsync(int orderId, ClaimsPrincipal user)
    {
        // STEP 1: read the order using only the number that arrived in the address.
        // The signed-in user (user) is never used: with /portal/orders/1 you read
        // order 1, whoever it belongs to.
        OrderDetail? order = await Ch01Shared.OrderByIdAsync(factory, orderId);

        // STEP 2: return the order to whoever asked for it (null only if it does not exist).
        return order;
    }
    #endregion
}
