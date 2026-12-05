using Rampart.Web.Domain;

namespace Rampart.Web.Chapters.Ch07.Secure;

#region book: state-machine
// The rules of an order's lifecycle, in one place:
// from each status you can go only to the listed statuses.
public static class OrderWorkflow
{
    private static readonly Dictionary<OrderStatus, OrderStatus[]> Allowed = new()
    {
        [OrderStatus.Draft]     = [OrderStatus.Approved, OrderStatus.Cancelled],
        [OrderStatus.Approved]  = [OrderStatus.Shipped, OrderStatus.Cancelled],
        [OrderStatus.Shipped]   = [],
        [OrderStatus.Cancelled] = [],
    };

    public static bool CanMove(OrderStatus from, OrderStatus to)
    {
        // STEP 1: look up the statuses reachable from the starting one.
        bool fromIsKnown = Allowed.TryGetValue(from, out OrderStatus[]? reachableStatuses);
        if (!fromIsKnown || reachableStatuses is null)
        {
            return false;
        }

        // STEP 2: the change is allowed only if the target status is in the list.
        bool isAllowed = reachableStatuses.Contains(to);
        return isAllowed;
    }
}
#endregion
