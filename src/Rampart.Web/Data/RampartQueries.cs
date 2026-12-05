using Dapper;
using Rampart.Web.Domain;

namespace Rampart.Web.Data;

// The reads used by the business-app pages. They contain no vulnerabilities:
// the vulnerable code lives only in the Chapters/*/Vulnerable folders.
public sealed class RampartQueries(DbConnectionFactory factory)
{
    private const string OrderSelect =
        """
        SELECT o.Id, o.Number, o.CustomerId, c.Name AS CustomerName, o.OrderDate, o.Status, o.Notes,
               COALESCE((SELECT SUM(l.Quantity * l.UnitPrice) FROM OrderLine l WHERE l.OrderId = o.Id), 0) AS Total
          FROM SalesOrder o JOIN Customer c ON c.Id = o.CustomerId
        """;

    private const string InvoiceSelect =
        """
        SELECT i.Id, i.CustomerId, c.Name AS CustomerName, i.OrderId, i.Year, i.Number,
               i.IssueDate, i.Status, i.Total
          FROM Invoice i JOIN Customer c ON c.Id = i.CustomerId
        """;

    public async Task<IReadOnlyList<Customer>> GetCustomersAsync()
    {
        await using var db = await factory.OpenAsync();
        return (await db.QueryAsync<Customer>("SELECT * FROM Customer ORDER BY Name;")).AsList();
    }

    public async Task<Customer?> GetCustomerAsync(int customerId)
    {
        await using var db = await factory.OpenAsync();
        return await db.QuerySingleOrDefaultAsync<Customer>("SELECT * FROM Customer WHERE Id = @customerId;", new { customerId });
    }

    public async Task<IReadOnlyList<Order>> GetOrdersAsync()
    {
        await using var db = await factory.OpenAsync();
        return (await db.QueryAsync<Order>(OrderSelect + " ORDER BY o.OrderDate DESC;")).AsList();
    }

    // The detail of an order for staff, who see the orders of every customer.
    public async Task<Order?> GetOrderAsync(int orderId)
    {
        await using var db = await factory.OpenAsync();
        return await db.QuerySingleOrDefaultAsync<Order>(OrderSelect + " WHERE o.Id = @orderId;", new { orderId });
    }

    public async Task<IReadOnlyList<OrderLine>> GetOrderLinesAsync(int orderId)
    {
        await using var db = await factory.OpenAsync();
        return (await db.QueryAsync<OrderLine>(
            "SELECT * FROM OrderLine WHERE OrderId = @orderId ORDER BY Id;", new { orderId })).AsList();
    }

    // The customer portal always reads filtering by the customer of the signed-in user.
    public async Task<IReadOnlyList<Order>> GetOrdersForCustomerAsync(int customerId)
    {
        await using var db = await factory.OpenAsync();
        return (await db.QueryAsync<Order>(
            OrderSelect + " WHERE o.CustomerId = @customerId ORDER BY o.OrderDate DESC;",
            new { customerId })).AsList();
    }

    // The customer changes the note only on their own orders, and only while they are drafts.
    // Returns false if the order is not theirs or is no longer a draft.
    public async Task<bool> UpdateDraftOrderNoteAsync(int orderId, int customerId, string? notes)
    {
        await using var db = await factory.OpenAsync();
        var changed = await db.ExecuteAsync(
            "UPDATE SalesOrder SET Notes = @notes WHERE Id = @orderId AND CustomerId = @customerId AND Status = @draft;",
            new { orderId, customerId, notes = string.IsNullOrWhiteSpace(notes) ? null : notes, draft = OrderStatus.Draft });
        return changed == 1;
    }

    public async Task<IReadOnlyList<Invoice>> GetInvoicesAsync()
    {
        await using var db = await factory.OpenAsync();
        return (await db.QueryAsync<Invoice>(
            InvoiceSelect + " ORDER BY i.Status = 0, i.Year DESC, i.Number DESC;")).AsList();
    }

    public async Task<IReadOnlyList<Invoice>> GetInvoicesForCustomerAsync(int customerId)
    {
        await using var db = await factory.OpenAsync();
        return (await db.QueryAsync<Invoice>(
            InvoiceSelect + " WHERE i.CustomerId = @customerId AND i.Status <> 0 ORDER BY i.Year DESC, i.Number DESC;",
            new { customerId })).AsList();
    }

    public async Task<Invoice?> GetInvoiceAsync(int invoiceId)
    {
        await using var db = await factory.OpenAsync();
        return await db.QuerySingleOrDefaultAsync<Invoice>(InvoiceSelect + " WHERE i.Id = @invoiceId;", new { invoiceId });
    }

    public async Task<IReadOnlyList<InvoiceLine>> GetInvoiceLinesAsync(int invoiceId)
    {
        await using var db = await factory.OpenAsync();
        return (await db.QueryAsync<InvoiceLine>(
            "SELECT * FROM InvoiceLine WHERE InvoiceId = @invoiceId ORDER BY Id;", new { invoiceId })).AsList();
    }

    public async Task<CompanySettings> GetCompanySettingsAsync()
    {
        await using var db = await factory.OpenAsync();
        return await db.QuerySingleAsync<CompanySettings>("SELECT CompanyName, PaymentAccount FROM CompanySettings WHERE Id = 1;");
    }

    public async Task<IReadOnlyList<Product>> GetProductsAsync()
    {
        await using var db = await factory.OpenAsync();
        return (await db.QueryAsync<Product>("SELECT * FROM Product ORDER BY Name;")).AsList();
    }

    public async Task<IReadOnlyList<Coupon>> GetCouponsAsync()
    {
        await using var db = await factory.OpenAsync();
        return (await db.QueryAsync<Coupon>("SELECT * FROM Coupon ORDER BY Code;")).AsList();
    }

    public async Task<IReadOnlyList<StoredDocument>> GetDocumentsAsync()
    {
        await using var db = await factory.OpenAsync();
        return (await db.QueryAsync<StoredDocument>("SELECT * FROM StoredDocument ORDER BY UploadedAt DESC;")).AsList();
    }

    public async Task<IReadOnlyList<StoredDocument>> GetOrderDocumentsAsync(int orderId)
    {
        await using var db = await factory.OpenAsync();
        return (await db.QueryAsync<StoredDocument>(
            "SELECT * FROM StoredDocument WHERE OrderId = @orderId ORDER BY UploadedAt DESC;",
            new { orderId })).AsList();
    }

    public async Task<DashboardFigures> GetDashboardAsync(int year)
    {
        await using var db = await factory.OpenAsync();
        return await db.QuerySingleAsync<DashboardFigures>(
            """
            SELECT
              COALESCE((SELECT SUM(Total) FROM Invoice WHERE Year = @year AND Status <> 0), 0) AS Invoiced,
              COALESCE((SELECT SUM(Total) FROM Invoice WHERE Year = @year AND Status = 1), 0)  AS ToCollect,
              (SELECT COUNT(*) FROM SalesOrder WHERE Status = 0)                                AS DraftOrders;
            """, new { year });
    }
}

public sealed record DashboardFigures(decimal Invoiced, decimal ToCollect, long DraftOrders);
