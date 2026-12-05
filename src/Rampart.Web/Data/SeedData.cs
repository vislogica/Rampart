using System.Data.Common;
using Dapper;
using Rampart.Web.Domain;
using Microsoft.AspNetCore.Identity;

namespace Rampart.Web.Data;

// The initial data of Paper & Co. It is always the same, so the examples in the book
// find the same customers, orders and invoice numbers.
public static class SeedData
{
    // Password of all demo users. It is written in the README: it is meant for local use only.
    public const string DemoPassword = "Rampart-Demo-2026";

    // Initial company bank account: the one printed on the invoices already issued (chapter 7).
    public const string PaymentAccount = "ABA 044000037 ACCT 1180-0098-7654";

    public static readonly (string Username, string DisplayName, string Email, UserRole Role, int? CustomerId)[] Users =
    [
        ("anna",   "Anna Reed",   "anna.reed@paperco.example",   UserRole.Admin,    null),
        ("mark",  "Mark Bishop", "mark.bishop@paperco.example", UserRole.Operator, null),
        ("greenfield",  "Greenfield Studio", "billing@greenfieldstudio.example", UserRole.Customer, 1),
        ("lumen",  "Lumen Optics", "orders@lumenoptics.example",   UserRole.Customer, 2),
    ];

    public static async Task InsertAsync(DbConnection db, DbTransaction tx)
    {
        await db.ExecuteAsync(
            """
            INSERT INTO Customer (Id, Name, TaxId, Email, Address, BankAccount, CreditLimit) VALUES
              (1, 'Greenfield Studio',    '31-4152637', 'billing@greenfieldstudio.example', '12 Linden Street, Columbus, OH 43215',      'ABA 044000037 ACCT 4410-0012-3456', 5000),
              (2, 'Lumen Optics',    '31-9876543', 'orders@lumenoptics.example',          '8 Main Street, Dayton, OH 45402',        'ABA 042000314 ACCT 7720-0456-7890', 3000),
              (3, 'Sunrise Bakery',  '34-5566778', 'info@sunrisebakery.example',          '3 Market Square, Toledo, OH 43604',       'ABA 041215663 ACCT 3305-0016-2854', 1500),
              (4, 'Northside Hardware', '34-4332211', 'purchasing@northsidehardware.example',     '41 Industrial Parkway, Cleveland, OH 44114',      'ABA 041000124 ACCT 9150-0567-8901', 8000);

            INSERT INTO Product (Id, Code, Name, UnitPrice) VALUES
              (1, 'PA-LT-500', 'Letter copy paper, 20 lb, ream of 500 sheets', 5.90),
              (2, 'TO-BK-12',  'Black toner for laser printer',     64.00),
              (3, 'PE-BL-50',  'Blue ballpoint pens, box of 50', 18.50),
              (4, 'BI-2R-10', 'Two-ring binders, pack of 10', 32.00),
              (5, 'CH-ERG-01', 'Ergonomic office chair',        189.00),
              (6, 'EN-10-500', '#10 window envelopes, box of 500',   27.40);

            INSERT INTO SalesOrder (Id, Number, CustomerId, OrderDate, Status, Notes) VALUES
              (1, 'ORD-2026-0101', 1, '2026-09-28', 2, 'Deliver to the second floor'),
              (2, 'ORD-2026-0102', 2, '2026-10-02', 2, NULL),
              (3, 'ORD-2026-0103', 1, '2026-10-09', 1, NULL),
              (4, 'ORD-2026-0104', 3, '2026-10-12', 1, 'Call before delivery'),
              (5, 'ORD-2026-0105', 2, '2026-10-15', 0, NULL),
              (6, 'ORD-2026-0106', 4, '2026-10-16', 0, NULL);

            INSERT INTO OrderLine (OrderId, ProductId, Description, Quantity, UnitPrice) VALUES
              (1, 1, 'Letter copy paper, 20 lb, ream of 500 sheets', 40, 5.90),
              (1, 2, 'Black toner for laser printer',     5, 64.00),
              (2, 3, 'Blue ballpoint pens, box of 50', 2, 18.50),
              (2, 6, '#10 window envelopes, box of 500',   2, 27.40),
              (3, 5, 'Ergonomic office chair',         4, 189.00),
              (4, 1, 'Letter copy paper, 20 lb, ream of 500 sheets',  10, 5.90),
              (4, 4, 'Two-ring binders, pack of 10', 1, 32.00),
              (5, 2, 'Black toner for laser printer',      2, 64.00),
              (6, 5, 'Ergonomic office chair',         6, 189.00);

            INSERT INTO Invoice (Id, CustomerId, OrderId, Year, Number, IssueDate, Status, Total) VALUES
              (1, 1, 1, 2026, 14, '2026-10-10', 2, 556.00),
              (2, 2, 2, 2026, 15, '2026-10-14', 1, 91.80),
              (3, 3, 4, 2026, NULL, NULL,       0, 91.00);

            INSERT INTO CompanySettings (Id, CompanyName, PaymentAccount) VALUES
              (1, 'Paper & Co. LLC', @PaymentAccount);

            UPDATE Invoice
               SET IssuedCustomerName    = (SELECT Name FROM Customer c WHERE c.Id = Invoice.CustomerId),
                   IssuedCustomerAddress = (SELECT Address FROM Customer c WHERE c.Id = Invoice.CustomerId),
                   IssuedPaymentAccount     = (SELECT PaymentAccount FROM CompanySettings)
             WHERE Status <> 0;

            INSERT INTO InvoiceLine (InvoiceId, Description, Quantity, UnitPrice) VALUES
              (1, 'Letter copy paper, 20 lb, ream of 500 sheets', 40, 5.90),
              (1, 'Black toner for laser printer',     5, 64.00),
              (2, 'Blue ballpoint pens, box of 50', 2, 18.50),
              (2, '#10 window envelopes, box of 500',   2, 27.40),
              (3, 'Letter copy paper, 20 lb, ream of 500 sheets', 10, 5.90),
              (3, 'Two-ring binders, pack of 10', 1, 32.00);

            INSERT INTO Coupon (Code, DiscountPercent, IsUsed, UsedByOrderId) VALUES
              ('WELCOME10', 10, 0, NULL),
              ('FALL15',   15, 0, NULL),
              ('LOYALTY20',   20, 1, 2);
            """, new { PaymentAccount }, transaction: tx);

        var hasher = new PasswordHasher<AppUser>();
        foreach (var u in Users)
        {
            var user = new AppUser { Username = u.Username };
            await db.ExecuteAsync(
                """
                INSERT INTO AppUser (Username, DisplayName, Email, PasswordHash, Role, CustomerId, IsActive)
                VALUES (@Username, @DisplayName, @Email, @PasswordHash, @Role, @CustomerId, 1);
                """,
                new
                {
                    u.Username, u.DisplayName, u.Email,
                    PasswordHash = hasher.HashPassword(user, DemoPassword),
                    Role = (int)u.Role, u.CustomerId,
                },
                tx);
        }
    }
}
