using Rampart.Web.Auth;
using Rampart.Web.Data;
using Rampart.Web.Domain;
using Rampart.Web.Lab;
using Microsoft.AspNetCore.Mvc;

namespace Rampart.Web.Infrastructure;

// The customer portal actions that come from a form, and the summary read by the public site.
public static class PortalEndpoints
{
    public sealed class NoteForm
    {
        public string? Notes { get; set; }
    }

    public static void MapPortalEndpoints(this IEndpointRouteBuilder app)
    {
        // The note of a draft order (page /portal/orders/{number}). The customer is taken
        // from the signed-in user: only the note of your own orders can change.
        // [FromForm] triggers the automatic antiforgery token check.
        // The note is saved as is: it is untrusted text, whoever shows it must encode it (chapter 2).
        app.MapPost("/portal/orders/{orderId:int}/note", async (int orderId, [FromForm] NoteForm form,
            HttpContext http, RampartQueries queries) =>
        {
            var customerId = http.User.GetCustomerId();
            if (customerId is null) return Results.Forbid();

            var saved = await queries.UpdateDraftOrderNoteAsync(orderId, customerId.Value, form.Notes);
            return Results.LocalRedirect($"/portal/orders/{orderId}?note={(saved ? "salvata" : "rifiutata")}");
        }).RequireAuthorization(Policies.Customer);

        // The summary of the signed-in customer (credit limit and invoices), as JSON. The public site of
        // Paper & Co., www.paperco.example, reads it to show it on the "My account" page: that is why
        // the service must tell the browser which other sites may read it (CORS, chapter 4, case 4.2).
        app.MapGet("/portal/api/status", async (HttpContext http, RampartQueries queries) =>
        {
            var customerId = http.User.GetCustomerId();
            if (customerId is null) return Results.Forbid();

            // The Lab decides which version of the code writes the CORS permission:
            // outside a trial it is always the secure one.
            var trial = new LabTrialState(ActiveTrial.Parse(http.Request.Cookies[ActiveTrial.CookieName]));
            if (trial.VariantFor(4, "open-cors") == CodeVariant.Vulnerable)
                Chapters.Ch04.Vulnerable.CorsHeaders.Apply(http);
            else
                Chapters.Ch04.Secure.CorsHeaders.Apply(http);

            var customer = await queries.GetCustomerAsync(customerId.Value);
            var invoices = await queries.GetInvoicesForCustomerAsync(customerId.Value);
            return Results.Ok(new
            {
                cliente = customer!.Name,
                partitaIva = customer.TaxId,
                fido = customer.CreditLimit,
                fatture = invoices.Select(i => new
                {
                    numero = $"{i.Number}/{i.Year}",
                    totale = i.Total,
                    pagata = i.Status == InvoiceStatus.Paid,
                }),
            });
        }).RequireAuthorization(Policies.Customer);
    }
}
