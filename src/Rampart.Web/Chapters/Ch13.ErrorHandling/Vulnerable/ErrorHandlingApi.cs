using System.Security.Claims;
using Rampart.Web.Auth;
using Rampart.Web.Data;
using Microsoft.AspNetCore.Mvc;

namespace Rampart.Web.Chapters.Ch13.Vulnerable;

// VULNERABLE VERSION. Deliberately insecure code, for the Lab only.
public static class ErrorHandlingApi
{
    // Case 13.1: issuing an invoice. POST /invoices/issue
    public static void MapIssue(RouteGroupBuilder group)
    {
        #region book: error-details-vulnerable
        // If the operation fails, the technical message of the exception (with the text of the database
        // error, that is, table and column names) is shown to the user in the error dialog.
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
                // STEP 2: something went wrong. The full text of the exception, with the names of
                // tables, columns and lines of code, ends up in the dialog the user sees.
                string errorDetails = ex.ToString();
                IResult response = Ch13Shared.ShowError(request.InvoiceId, errorDetails);
                return response;
            }
        });
        #endregion
    }

    // Case 13.2: the private note of an order. GET /orders/{orderId}/note
    public static void MapNote(RouteGroupBuilder group)
    {
        #region book: fail-open-vulnerable
        // Only the owning customer should read the order note. But if the owner check
        // throws an exception, the code ignores it and lets the request through.
        group.MapGet("/orders/{orderId:int}/note", async (int orderId, ClaimsPrincipal user, DbConnectionFactory factory) =>
        {
            try
            {
                // STEP 1: read the user's customer. If the user is not a customer (for example
                // an operator) the value is missing and int.Parse throws an exception.
                string? customerIdText = user.FindFirstValue(RampartClaims.CustomerId);
                int customerId = int.Parse(customerIdText!);

                // STEP 2: check that the order belongs to the customer.
                bool isOwner = await Ch13Shared.IsOwnerAsync(factory, orderId, customerId);
                if (!isOwner)
                {
                    return Results.StatusCode(StatusCodes.Status403Forbidden);
                }
            }
            catch
            {
                // STEP 3: the check failed: carry on instead of denying (fail open).
            }

            // STEP 4: return the private note to whoever got this far.
            IResult response = Results.Ok(new { note = Ch13Shared.OrderNote });
            return response;
        });
        #endregion
    }
}
