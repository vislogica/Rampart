using System.Security.Claims;
using Rampart.Web.Auth;
using Rampart.Web.Domain;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrderLine = Rampart.Web.Chapters.Ch08.Entities.OrderLine;

namespace Rampart.Web.Chapters.Ch08.Vulnerable;

// VULNERABLE VERSION. Deliberately insecure code, for the Lab only.
// Customer portal: the customer adds a product to one of their draft orders.
public static class OrderLineApi
{
    public static void Map(RouteGroupBuilder group)
    {
        #region book: order-line-vulnerable
        // The cart's "Confirm" form sends the line ready-made: product, description,
        // quantity and price. [FromForm] fills the entity with every field it finds.
        group.MapPost("/orders/{orderId:int}/lines", async (int orderId, [FromForm] OrderLine line,
            ClaimsPrincipal principal, Ch08DbContext db) =>
        {
            // STEP 1: order ownership and status are checked: the problem is elsewhere.
            int? customerId = principal.GetCustomerId();
            bool isOwnDraft = await db.Orders.AnyAsync(o =>
                o.Id == orderId && o.CustomerId == customerId && o.Status == OrderStatus.Draft);
            if (!isOwnDraft)
            {
                return Results.LocalRedirect($"/portal/orders/{orderId}?error=The%20order%20cannot%20be%20changed.");
            }

            // STEP 2: the line arrived ready-made from the client, with description and price written
            // by them (for example UnitPrice=0.01). It is attached to the order...
            line.OrderId = orderId;

            // STEP 3: ...and saved as is, with the price chosen by the client.
            db.OrderLines.Add(line);
            await db.SaveChangesAsync();

            // STEP 4: go back to the order, with the outcome.
            IResult response = Results.LocalRedirect($"/portal/orders/{orderId}?result=saved");
            return response;
        });
        #endregion
    }
}
