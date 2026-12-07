using System.Data.Common;
using Dapper;
using Rampart.Web.Data;

namespace Rampart.Web.Chapters.Ch07.Vulnerable;

// VULNERABLE VERSION. Deliberately insecure code, for the Lab only.
public sealed class InvoiceService(DbConnectionFactory db) : IInvoiceService
{
    #region book: invoice-edit-vulnerable
    public async Task UpdateLineAsync(int invoiceId, int lineId, UpdateInvoiceLineRequest request)
    {
        // STEP 1: open the connection and begin a transaction.
        await using DbConnection connection = await db.OpenAsync();
        await using DbTransaction transaction = await connection.BeginTransactionAsync();

        // STEP 2: update the invoice line. No condition on the status:
        // the line changes even if the invoice is already issued and sent to the customer.
        string sql =
            """
            UPDATE InvoiceLine
               SET Quantity = @Quantity, UnitPrice = @UnitPrice
             WHERE Id = @lineId AND InvoiceId = @invoiceId;
            """;
        object parameters = new { request.Quantity, request.UnitPrice, lineId, invoiceId };
        int updatedRows = await connection.ExecuteAsync(sql, parameters, transaction);

        // STEP 3: no line updated: the line does not exist.
        if (updatedRows == 0)
        {
            throw new KeyNotFoundException();
        }

        // STEP 4: recalculate the invoice total and commit the transaction.
        object totalParameters = new { invoiceId };
        await connection.ExecuteAsync(InvoiceSql.RecalculateTotal, totalParameters, transaction);
        await transaction.CommitAsync();
    }
    #endregion

    #region book: document-vulnerable
    public async Task<InvoiceDocument?> GetDocumentAsync(int invoiceId)
    {
        // STEP 1: open the database connection.
        await using DbConnection connection = await db.OpenAsync();

        // STEP 2: read the document data. Customer and bank account are taken from today's data,
        // not from the data as of the issue date: if someone changes the bank account, it also changes
        // on the invoices already issued.
        string sql =
            """
            SELECT i.Year || '/' || printf('%03d', i.Number) AS Number, i.IssueDate,
                   c.Name AS CustomerName, c.Address AS CustomerAddress,
                   s.PaymentAccount, i.Total
              FROM Invoice i
              JOIN Customer c ON c.Id = i.CustomerId
              CROSS JOIN CompanySettings s
             WHERE i.Id = @invoiceId AND i.Status <> 0;
            """;
        object parameters = new { invoiceId };
        InvoiceDocument? document = await connection.QuerySingleOrDefaultAsync<InvoiceDocument>(sql, parameters);
        return document;
    }
    #endregion
}
