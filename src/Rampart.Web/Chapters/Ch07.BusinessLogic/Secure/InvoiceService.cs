using System.Data.Common;
using Dapper;
using Rampart.Web.Data;
using Rampart.Web.Domain;

namespace Rampart.Web.Chapters.Ch07.Secure;

// SECURE VERSION.
public sealed class InvoiceService(DbConnectionFactory db) : IInvoiceService
{
    #region book: invoice-edit-secure
    public async Task UpdateLineAsync(int invoiceId, int lineId, UpdateInvoiceLineRequest request)
    {
        // STEP 1: open the connection and begin a transaction.
        await using DbConnection connection = await db.OpenAsync();
        await using DbTransaction transaction = await connection.BeginTransactionAsync();

        // STEP 2: update the line only if the invoice is still a draft. The condition on the
        // status is inside the same statement: check and change happen together.
        string sql =
            """
            UPDATE InvoiceLine
               SET Quantity = @Quantity, UnitPrice = @UnitPrice
             WHERE Id = @lineId AND InvoiceId = @invoiceId
               AND EXISTS (SELECT 1 FROM Invoice WHERE Id = @invoiceId AND Status = @draft);
            """;
        int draftStatus = (int)InvoiceStatus.Draft;
        object parameters = new { request.Quantity, request.UnitPrice, lineId, invoiceId, draft = draftStatus };
        int updatedRows = await connection.ExecuteAsync(sql, parameters, transaction);

        // STEP 3: zero lines updated: the line does not exist, or the invoice is no longer a draft.
        // We look at which of the two it is, to give the right error.
        if (updatedRows == 0)
        {
            string countSql = "SELECT COUNT(*) FROM InvoiceLine WHERE Id = @lineId AND InvoiceId = @invoiceId;";
            object countParameters = new { lineId, invoiceId };
            long lineCount = await connection.ExecuteScalarAsync<long>(countSql, countParameters, transaction);

            bool lineExists = lineCount > 0;
            if (!lineExists)
            {
                throw new KeyNotFoundException();
            }
            throw new BusinessRuleException("The invoice has already been issued: it cannot be edited, only corrected with a credit note.");
        }

        // STEP 4: recalculate the invoice total and commit the transaction.
        object totalParameters = new { invoiceId };
        await connection.ExecuteAsync(InvoiceSql.RecalculateTotal, totalParameters, transaction);
        await transaction.CommitAsync();
    }
    #endregion

    #region book: document-secure
    public async Task<InvoiceDocument?> GetDocumentAsync(int invoiceId)
    {
        // STEP 1: open the database connection.
        await using DbConnection connection = await db.OpenAsync();

        // STEP 2: the document uses the data copied into the invoice at issue time:
        // if tomorrow the customer details or the company bank account change, the issued invoice stays as it was.
        string sql =
            """
            SELECT i.Year || '/' || printf('%03d', i.Number) AS Number, i.IssueDate,
                   i.IssuedCustomerName AS CustomerName, i.IssuedCustomerAddress AS CustomerAddress,
                   i.IssuedPaymentAccount AS PaymentAccount, i.Total
              FROM Invoice i
             WHERE i.Id = @invoiceId AND i.Status <> 0;
            """;
        object parameters = new { invoiceId };
        InvoiceDocument? document = await connection.QuerySingleOrDefaultAsync<InvoiceDocument>(sql, parameters);
        return document;
    }
    #endregion
}
