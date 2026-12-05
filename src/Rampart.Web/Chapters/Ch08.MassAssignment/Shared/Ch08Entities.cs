using Rampart.Web.Domain;

namespace Rampart.Web.Chapters.Ch08.Entities;

// The chapter 8 EF Core entities: one class per table, with properties that can be
// read and written. They are the classes EF Core saves to the database.

#region book: user-entity
public sealed class User
{
    public int Id { get; set; }
    public string Username { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public string Email { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public UserRole Role { get; set; }          // Admin, Operator or Customer
    public int? CustomerId { get; set; }        // the customer the portal user belongs to
    public bool IsActive { get; set; }
}
#endregion

#region book: order-line-entity
public sealed class OrderLine
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public int ProductId { get; set; }
    public string Description { get; set; } = "";
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
}
#endregion

// Of orders and products only a few columns are needed.
public sealed class Order
{
    public int Id { get; set; }
    public int CustomerId { get; set; }
    public OrderStatus Status { get; set; }
}

public sealed class Product
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public decimal UnitPrice { get; set; }
}
