using System.Security.Claims;
using Rampart.Web.Auth;
using Rampart.Web.Data;
using Microsoft.AspNetCore.Mvc;

namespace Rampart.Web.Chapters.Ch13.Secure;

// SECURE VERSION.
public static class ErrorHandlingApi
{
    // Case 13.1: issuing an invoice. POST /invoices/issue
    public static void MapIssue(RouteGroupBuilder group, ILogger logger)
    {
        #region book: error-details-secure
        // The error detail is written to the internal log, with a reference; the client gets
        // only a generic message and the same reference, for support.
        group.MapPost("/invoices/issue", async ([FromForm] IssueInvoiceRequest request, DbConnectionFactory factory) =>
        {
            try
            {
                // STEP 1: try to issue the invoice.
                await Ch13Shared.IssueInvoiceAsync(factory, request);
                return Results.LocalRedirect("/invoices");
            }
            catch (Exception ex)
            {
                // STEP 2: a short, random reference, to find the error in the log.
                string guidText = Guid.NewGuid().ToString("N");
                string reference = guidText.Substring(0, 8);

                // STEP 3: the technical detail goes only to the internal log.
                logger.LogWarning(ex, "Issuing the invoice failed (ref. {Reference}).", reference);

                // STEP 4: the user gets a generic message, with the reference for support.
                string message = $"The operation failed. Support reference: {reference}.";
                IResult response = Ch13Shared.ShowError(request.InvoiceId, message);
                return response;
            }
        });
        #endregion
    }

    // Case 13.2: the private note of an order. GET /orders/{orderId}/note
    public static void MapNote(RouteGroupBuilder group, ILogger logger)
    {
        #region book: fail-open-secure
        // The check result starts from "not authorized"; if the check fails, it stays
        // "not authorized" (fail closed): when in doubt, deny, do not grant.
        group.MapGet("/orders/{orderId:int}/note", async (int orderId, ClaimsPrincipal user, DbConnectionFactory factory) =>
        {
            // STEP 1: start from "not authorized".
            bool isOwner = false;
            try
            {
                // STEP 2: read the user's customer with TryParse: if it is missing, there is no
                // exception and isOwner stays false.
                string? customerIdText = user.FindFirstValue(RampartClaims.CustomerId);
                bool hasCustomerId = int.TryParse(customerIdText, out int customerId);
                if (hasCustomerId)
                {
                    // STEP 3: check that the order belongs to the customer.
                    isOwner = await Ch13Shared.IsOwnerAsync(factory, orderId, customerId);
                }
            }
            catch (Exception ex)
            {
                // STEP 4: the check failed: log the error and stay at
                // "not authorized" (fail closed).
                logger.LogWarning(ex, "Owner check failed for order {OrderId}.", orderId);
                isOwner = false;
            }

            // STEP 5: the note is shown only to whoever is surely the owner.
            if (!isOwner)
            {
                return Results.StatusCode(StatusCodes.Status403Forbidden);
            }
            IResult response = Results.Ok(new { note = Ch13Shared.OrderNote });
            return response;
        });
        #endregion
    }
}
