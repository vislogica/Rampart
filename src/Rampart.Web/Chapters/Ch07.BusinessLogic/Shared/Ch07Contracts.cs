using Rampart.Web.Domain;

namespace Rampart.Web.Chapters.Ch07;

// The requests and services of chapter 7. The vulnerable and secure versions implement
// the same interfaces: only the code inside changes, not the way it is called.

public sealed record UpdateInvoiceLineRequest(int Quantity, decimal UnitPrice);

public sealed record AddOrderLineRequest(int ProductId, int Quantity);

// What appears on the invoice document (the PDF, in a real business app).
public sealed class InvoiceDocument
{
    public string Number { get; init; } = "";
    public DateTime? IssueDate { get; init; }
    public string CustomerName { get; init; } = "";
    public string CustomerAddress { get; init; } = "";
    public string PaymentAccount { get; init; } = "";
    public decimal Total { get; init; }
}

public interface IInvoiceService
{
    Task UpdateLineAsync(int invoiceId, int lineId, UpdateInvoiceLineRequest request);

    Task<InvoiceDocument?> GetDocumentAsync(int invoiceId);
}

public interface IOrderService
{
    Task ChangeStatusAsync(int orderId, OrderStatus newStatus);

    // customerId is the signed-in user's customer: a customer adds lines only to their own orders.
    Task AddLineAsync(int orderId, int customerId, AddOrderLineRequest request);
}

// A broken business rule. The endpoints turn it into a 400 or 409 response.
public sealed class BusinessRuleException(string message, int statusCode = StatusCodes.Status409Conflict)
    : Exception(message)
{
    public int StatusCode { get; } = statusCode;
}

internal static class InvoiceSql
{
    public const string RecalculateTotal =
        """
        UPDATE Invoice
           SET Total = (SELECT COALESCE(SUM(Quantity * UnitPrice), 0) FROM InvoiceLine WHERE InvoiceId = @invoiceId)
         WHERE Id = @invoiceId;
        """;
}
