using System.Security.Claims;
using Rampart.Web.Auth;
using Rampart.Web.Domain;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrderLine = Rampart.Web.Chapters.Ch08.Entities.OrderLine;
using Product = Rampart.Web.Chapters.Ch08.Entities.Product;

namespace Rampart.Web.Chapters.Ch08.Secure;

// SECURE VERSION.
public static class OrderLineApi
{
    public const int MaxQuantity = 1000;

    public static void Map(RouteGroupBuilder group)
    {
        #region book: order-line-secure
        // [FromForm] fills only the two fields of AddOrderLineRequest: description and price, if
        // the form sends them, have nowhere to go.
        group.MapPost("/orders/{orderId:int}/lines", async (int orderId, [FromForm] AddOrderLineRequest request,
            ClaimsPrincipal principal, Ch08DbContext db) =>
        {
            // STEP 1: the quantity must be between 1 and the maximum that is really sold.
            int quantity = request.Quantity;
            bool quantityIsValid = quantity >= 1 && quantity <= MaxQuantity;
            if (!quantityIsValid)
            {
                string error = Uri.EscapeDataString($"The quantity must be between 1 and {MaxQuantity}.");
                return Results.LocalRedirect($"/portal/orders/{orderId}?error={error}");
            }

            // STEP 2: the order must belong to the signed-in customer and still be a draft.
            int? customerId = principal.GetCustomerId();
            bool isOwnDraft = await db.Orders.AnyAsync(o =>
                o.Id == orderId && o.CustomerId == customerId && o.Status == OrderStatus.Draft);
            if (!isOwnDraft)
            {
                return Results.LocalRedirect($"/portal/orders/{orderId}?error=The%20order%20cannot%20be%20changed.");
            }

            // STEP 3: read the product from the price list.
            Product? product = await db.Products.FindAsync(request.ProductId);
            if (product is null)
            {
                return Results.LocalRedirect($"/portal/orders/{orderId}?error=Product%20not%20found.");
            }

            // STEP 4: the server builds the line: description and price come from the price list.
            OrderLine line = new OrderLine
            {
                OrderId = orderId,
                ProductId = product.Id,
                Description = product.Name,
                Quantity = quantity,
                UnitPrice = product.UnitPrice,
            };

            // STEP 5: save the line and go back to the order, with the outcome.
            db.OrderLines.Add(line);
            await db.SaveChangesAsync();
            IResult response = Results.LocalRedirect($"/portal/orders/{orderId}?result=saved");
            return response;
        });
        #endregion
    }
}
