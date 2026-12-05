using System.Security.Claims;
using Rampart.Web.Auth;
using Rampart.Web.Data;

namespace Rampart.Web.Chapters.Ch01.Secure;

// SECURE VERSION.
// Reads the order shown by the portal page /portal/orders/{number}.
public sealed class OrderDetailReader(DbConnectionFactory factory)
{
    #region book: idor-secure
    // Case 1.1. The order is read by number and by signed-in customer together: if it is not theirs,
    // nothing comes back. The customer is taken from the signed-in user, never from the address.
    public async Task<OrderDetail?> ReadAsync(int orderId, ClaimsPrincipal user)
    {
        // STEP 1: read the customer from the signed-in user, not from what arrives in the address.
        int? customerId = user.GetCustomerId();

        // STEP 2: if the user is not a portal customer, there is no order to show.
        if (customerId is null)
        {
            return null;
        }

        // STEP 3: read the order by number AND by customer: if it is not theirs, nothing comes back.
        OrderDetail? order = await Ch01Shared.OrderForCustomerAsync(factory, orderId, customerId.Value);

        // STEP 4: order that does not exist or belongs to another customer: null in both cases,
        // and the page shows "Order not found".
        return order;
    }
    #endregion
}
