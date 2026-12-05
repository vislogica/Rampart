using System.Security.Claims;
using Rampart.Web.Auth;
using Rampart.Web.Data;
using Microsoft.AspNetCore.Mvc;

namespace Rampart.Web.Chapters.Ch13.Vulnerable;

// VERSIONE VULNERABILE. Codice volutamente insicuro, solo per il Laboratorio.
public static class ErrorHandlingApi
{
    // Caso 13.1: emissione di una fattura. POST /invoices/issue
    public static void MapIssue(RouteGroupBuilder group)
    {
        #region libro: errore-dettagli-vulnerabile
        // Se l'operazione fallisce, il messaggio tecnico dell'eccezione (con il testo dell'errore del
        // database, cioè nomi di tabelle e colonne) viene mostrato all'utente nella finestra di errore.
        group.MapPost("/invoices/issue", async ([FromForm] IssueInvoiceRequest request, DbConnectionFactory factory) =>
        {
            try
            {
                // PASSO 1: si prova a emettere la fattura.
                await Ch13Shared.IssueInvoiceAsync(factory, request);
                return Results.LocalRedirect("/invoices");
            }
            catch (Exception ex)
            {
                // PASSO 2: qualcosa è andato storto. Il testo completo dell'eccezione, con nomi di
                // tabelle, colonne e righe di codice, finisce nella finestra che vede l'utente.
                string errorDetails = ex.ToString();
                IResult response = Ch13Shared.ShowError(request.InvoiceId, errorDetails);
                return response;
            }
        });
        #endregion
    }

    // Caso 13.2: nota riservata di un ordine. GET /orders/{orderId}/note
    public static void MapNote(RouteGroupBuilder group)
    {
        #region libro: fail-open-vulnerabile
        // Solo il cliente proprietario dovrebbe leggere la nota dell'ordine. Ma se il controllo del
        // proprietario lancia un'eccezione, il codice la ignora e lascia passare.
        group.MapGet("/orders/{orderId:int}/note", async (int orderId, ClaimsPrincipal user, DbConnectionFactory factory) =>
        {
            try
            {
                // PASSO 1: si legge il cliente dell'utente. Se l'utente non è un cliente (per esempio
                // è un operatore) il valore manca e int.Parse lancia un'eccezione.
                string? customerIdText = user.FindFirstValue(RampartClaims.CustomerId);
                int customerId = int.Parse(customerIdText!);

                // PASSO 2: si controlla che l'ordine sia del cliente.
                bool isOwner = await Ch13Shared.IsOwnerAsync(factory, orderId, customerId);
                if (!isOwner)
                {
                    return Results.StatusCode(StatusCodes.Status403Forbidden);
                }
            }
            catch
            {
                // PASSO 3: il controllo è fallito: si tira dritto invece di negare (fail open).
            }

            // PASSO 4: si restituisce la nota riservata a chiunque sia arrivato fin qui.
            IResult response = Results.Ok(new { note = Ch13Shared.OrderNote });
            return response;
        });
        #endregion
    }
}
