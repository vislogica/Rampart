using System.Data.Common;
using Dapper;
using Rampart.Web.Data;
using Rampart.Web.Domain;

namespace Rampart.Web.Chapters.Ch01;

// Data and reads shared by the two chapter 1 cases.

// The detail of an order, as the portal page /portal/orders/{number} shows it.
public sealed class OrderDetail
{
    public int Id { get; init; }
    public string Number { get; init; } = "";
    public string CustomerName { get; init; } = "";
    public DateTime OrderDate { get; init; }
    public OrderStatus Status { get; init; }
    public string? Notes { get; init; }
    public decimal Total { get; init; }
    public IReadOnlyList<OrderDetailLine> Lines { get; set; } = [];
}

public sealed class OrderDetailLine
{
    public string Description { get; init; } = "";
    public int Quantity { get; init; }
    public decimal UnitPrice { get; init; }
}

// A row of the staff customer list: it holds confidential data (tax ID, bank account, credit limit).
public sealed record CustomerRow(string Name, string TaxId, string Email, string Address, string BankAccount, decimal CreditLimit);

// The result of reading the customer list: the list, or "access denied".
public sealed record CustomerListResult(bool AccessDenied, IReadOnlyList<CustomerRow> Customers);

public static class Ch01Shared
{
    private const string OrderSql =
        """
        SELECT o.Id, o.Number, c.Name AS CustomerName, o.OrderDate, o.Status, o.Notes,
               (SELECT COALESCE(SUM(l.Quantity * l.UnitPrice), 0) FROM OrderLine l WHERE l.OrderId = o.Id) AS Total
          FROM SalesOrder o JOIN Customer c ON c.Id = o.CustomerId
        """;

    // An order read by number only, with no check on the customer (used by the vulnerable version).
    public static async Task<OrderDetail?> OrderByIdAsync(DbConnectionFactory factory, int orderId)
    {
        // STEP 1: si apre la connessione al database.
        await using DbConnection connection = await factory.OpenAsync();

        // STEP 2: the query filters by order number only.
        string sql = OrderSql + " WHERE o.Id = @orderId;";
        object parameters = new { orderId };

        // STEP 3: read the order (null if it does not exist) and, if found, its lines.
        OrderDetail? order = await connection.QuerySingleOrDefaultAsync<OrderDetail>(sql, parameters);
        if (order is not null)
        {
            order.Lines = await LinesAsync(connection, order.Id);
        }
        return order;
    }

    // An order read by number and customer: if it is not the customer's, nothing comes back (secure version).
    public static async Task<OrderDetail?> OrderForCustomerAsync(DbConnectionFactory factory, int orderId, int customerId)
    {
        // STEP 1: si apre la connessione al database.
        await using DbConnection connection = await factory.OpenAsync();

        // STEP 2: the query filters by order number AND by customer.
        string sql = OrderSql + " WHERE o.Id = @orderId AND o.CustomerId = @customerId;";
        object parameters = new { orderId, customerId };

        // STEP 3: read the order (null if it does not exist or belongs to another customer) and, if found, its lines.
        OrderDetail? order = await connection.QuerySingleOrDefaultAsync<OrderDetail>(sql, parameters);
        if (order is not null)
        {
            order.Lines = await LinesAsync(connection, order.Id);
        }
        return order;
    }

    // The list of all customers with their confidential data: only staff see it.
    public static async Task<IReadOnlyList<CustomerRow>> AllCustomersAsync(DbConnectionFactory factory)
    {
        // STEP 1: si apre la connessione al database.
        await using DbConnection connection = await factory.OpenAsync();

        // STEP 2: read all the customers, ordered by name.
        string sql = "SELECT Name, TaxId, Email, Address, BankAccount, CreditLimit FROM Customer ORDER BY Name;";
        IEnumerable<CustomerRow> rows = await connection.QueryAsync<CustomerRow>(sql);

        // STEP 3: turn the result into a list.
        List<CustomerRow> customers = rows.ToList();
        return customers;
    }

    // The lines of an order, in the order they were entered.
    private static async Task<IReadOnlyList<OrderDetailLine>> LinesAsync(DbConnection connection, int orderId)
    {
        string sql = "SELECT Description, Quantity, UnitPrice FROM OrderLine WHERE OrderId = @orderId ORDER BY Id;";
        object parameters = new { orderId };
        IEnumerable<OrderDetailLine> rows = await connection.QueryAsync<OrderDetailLine>(sql, parameters);
        List<OrderDetailLine> lines = rows.ToList();
        return lines;
    }
}
