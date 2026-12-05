using System.Collections.Concurrent;
using System.Data.Common;
using Dapper;
using Rampart.Web.Data;

namespace Rampart.Web.Chapters.Ch13;

// Data and helpers shared by the two chapter 13 cases.

// The "Issue the invoice" form of a draft's edit page: the number is chosen by hand.
public sealed class IssueInvoiceRequest
{
    public int InvoiceId { get; set; }
    public int Year { get; set; }
    public int Number { get; set; }
}

public static class Ch13Shared
{
    // Issues a draft invoice with the given year and number, copying today's bill-to details and
    // bank account onto the document. If the number is already used in that year, the database's unique index
    // makes the operation fail with an exception.
    public static async Task IssueInvoiceAsync(DbConnectionFactory factory, IssueInvoiceRequest request)
    {
        // STEP 1: open the database connection.
        await using DbConnection connection = await factory.OpenAsync();

        // STEP 2: issue the invoice (exception if year and number are already used).
        string sql =
            """
            UPDATE Invoice
               SET Year = @Year, Number = @Number, Status = 1, IssueDate = date('now'),
                   IssuedCustomerName    = (SELECT Name FROM Customer c WHERE c.Id = Invoice.CustomerId),
                   IssuedCustomerAddress = (SELECT Address FROM Customer c WHERE c.Id = Invoice.CustomerId),
                   IssuedPaymentAccount     = (SELECT PaymentAccount FROM CompanySettings)
             WHERE Id = @InvoiceId AND Status = 0;
            """;
        await connection.ExecuteAsync(sql, request);
    }

    // The issuing error messages waiting to be shown, by key. The text can be
    // long (a stack trace): only the key travels in the address.
    private static readonly ConcurrentDictionary<string, string> PendingErrors = new();

    // Goes back to the draft's page, which opens a dialog with the error message. The text arrives
    // as is from the code of the version under trial.
    public static IResult ShowError(int invoiceId, string text)
    {
        string key = Guid.NewGuid().ToString("N");
        PendingErrors[key] = text;
        return Results.LocalRedirect($"/invoices/{invoiceId}/edit?issue-error={key}");
    }

    // The error message to show in the dialog, if the key is known.
    public static string? FindError(string? key) =>
        key is not null && PendingErrors.TryGetValue(key, out string? text) ? text : null;

    // True if the order belongs to the given customer.
    public static async Task<bool> IsOwnerAsync(DbConnectionFactory factory, int orderId, int customerId)
    {
        // STEP 1: open the database connection.
        await using DbConnection connection = await factory.OpenAsync();

        // STEP 2: ask whether an order with that number exists AND belongs to that customer.
        string sql = "SELECT EXISTS(SELECT 1 FROM SalesOrder WHERE Id = @orderId AND CustomerId = @customerId);";
        object parameters = new { orderId, customerId };
        bool isOwner = await connection.ExecuteScalarAsync<bool>(sql, parameters);
        return isOwner;
    }

    public const string OrderNote = "Private note: delivery agreed with the internal contact, gate code 4417.";
}
