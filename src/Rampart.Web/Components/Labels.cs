using Rampart.Web.Domain;
using MudBlazor;

namespace Rampart.Web.Components;

// Display texts and colors for roles and statuses.
public static class Labels
{
    public static string Role(UserRole role) => role switch
    {
        UserRole.Admin => "Administrator",
        UserRole.Operator => "Operator",
        _ => "Customer",
    };

    public static string Role(string? role) =>
        Enum.TryParse<UserRole>(role, out var parsed) ? Role(parsed) : "";

    public static (string Text, Color Color) Order(OrderStatus status) => status switch
    {
        OrderStatus.Draft => ("Draft", Color.Default),
        OrderStatus.Approved => ("Approved", Color.Info),
        OrderStatus.Shipped => ("Shipped", Color.Success),
        _ => ("Cancelled", Color.Error),
    };

    public static (string Text, Color Color) Invoice(InvoiceStatus status) => status switch
    {
        InvoiceStatus.Draft => ("Draft", Color.Default),
        InvoiceStatus.Issued => ("Issued", Color.Info),
        _ => ("Paid", Color.Success),
    };

    public static string Money(decimal amount) => amount.ToString("C2", System.Globalization.CultureInfo.GetCultureInfo("en-US"));
}
