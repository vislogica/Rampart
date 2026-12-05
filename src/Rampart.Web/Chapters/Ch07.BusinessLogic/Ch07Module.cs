using Rampart.Web.Auth;
using Rampart.Web.Chapters.Ch07.Scenarios;
using Rampart.Web.Domain;
using Rampart.Web.Lab;
using Microsoft.AspNetCore.Mvc;

namespace Rampart.Web.Chapters.Ch07;

// Chapter 7 — Business logic and insecure design.
// Registers the two versions of the services and the form actions of the real pages that use them:
// editing an invoice, the bank account in the settings, the order status buttons and
// adding an item from the customer portal.
public sealed class Ch07Module : ILabChapterModule
{
    public int Chapter => 7;

    public sealed class InvoiceLineForm
    {
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
    }

    public sealed class BankAccountForm
    {
        public string? BankAccount { get; set; }
    }

    public sealed class OrderStatusForm
    {
        public OrderStatus Status { get; set; }
    }

    public sealed class OrderLineForm
    {
        public int ProductId { get; set; }
        public int Quantity { get; set; }
    }

    public void AddServices(IServiceCollection services)
    {
        services.AddKeyedSingleton<IInvoiceService, Vulnerable.InvoiceService>(CodeVariant.Vulnerable);
        services.AddKeyedSingleton<IInvoiceService, Secure.InvoiceService>(CodeVariant.Secure);
        services.AddKeyedSingleton<IOrderService, Vulnerable.OrderService>(CodeVariant.Vulnerable);
        services.AddKeyedSingleton<IOrderService, Secure.OrderService>(CodeVariant.Secure);
        services.AddSingleton<CompanySettingsService>();

        services.AddSingleton<ILabCase, IssuedInvoiceCase>();
        services.AddSingleton<ILabCase, FrozenDataCase>();
        services.AddSingleton<ILabCase, SkippedStateCase>();
        services.AddSingleton<ILabCase, NegativeQuantityCase>();
    }

    public void MapEndpoints(IEndpointRouteBuilder app)
    {
        // The form actions. Inside, the Lab chooses which version of the code answers
        // (vulnerable or secure) by reading the trial cookie: outside a trial it is always the
        // secure one. After the action we go back to the page, with the outcome or the error message in the address.
        // [FromForm] triggers the automatic check of the antiforgery token.

        // 7.1 Issued invoice still editable: the form of the /invoices/{number}/edit page.
        app.MapPost("/invoices/{invoiceId:int}/lines/{lineId:int}",
                (int invoiceId, int lineId, [FromForm] InvoiceLineForm form, HttpContext http, IServiceProvider sp) =>
                    RunAndReturnAsync($"/invoices/{invoiceId}/edit", () =>
                        Service<IInvoiceService>(http, sp, "issued-invoice")
                            .UpdateLineAsync(invoiceId, lineId, new UpdateInvoiceLineRequest(form.Quantity, form.UnitPrice))))
            .RequireAuthorization(Policies.Staff);

        // 7.2 Legitimate operation reserved for administrators (changing the company bank account), the same in
        // both versions: the form of the /settings page. The difference is in the invoice document.
        app.MapPost("/settings/bank-account",
                (HttpContext http, [FromForm] BankAccountForm form, CompanySettingsService settings) =>
                    RunAndReturnAsync("/settings", () =>
                        settings.ChangePaymentAccountAsync((form.BankAccount ?? "").Trim(), http.User.Identity!.Name!)))
            .RequireAuthorization(p => p.RequireRole("Admin"));

        // 7.3 Status change: the "Approve", "Ship" and "Cancel order" buttons of the /orders/{number} page.
        app.MapPost("/orders/{orderId:int}/status",
                (int orderId, [FromForm] OrderStatusForm form, HttpContext http, IServiceProvider sp) =>
                    RunAndReturnAsync($"/orders/{orderId}", () =>
                        Service<IOrderService>(http, sp, "skipped-state").ChangeStatusAsync(orderId, form.Status)))
            .RequireAuthorization(Policies.Staff);

        // 7.4 Negative quantity: the "Add to order" form of the /portal/orders/{number} page.
        // The customer is read from the signed-in user, never from the request.
        app.MapPost("/portal/orders/{orderId:int}/lines",
                (int orderId, [FromForm] OrderLineForm form, HttpContext http, IServiceProvider sp) =>
                {
                    var customerId = http.User.GetCustomerId();
                    if (customerId is null) return Task.FromResult(Results.Forbid());
                    return RunAndReturnAsync($"/portal/orders/{orderId}", () =>
                        Service<IOrderService>(http, sp, "negative-quantity")
                            .AddLineAsync(orderId, customerId.Value, new AddOrderLineRequest(form.ProductId, form.Quantity)));
                })
            .RequireAuthorization(Policies.Customer);
    }

    // Chooses the version of the code (vulnerable or secure) based on the cookie of the trial in progress.
    private static T Service<T>(HttpContext http, IServiceProvider sp, string caseSlug) where T : notnull
    {
        var trial = new LabTrialState(ActiveTrial.Parse(http.Request.Cookies[ActiveTrial.CookieName]));
        CodeVariant variant = trial.VariantFor(7, caseSlug);
        return sp.GetRequiredKeyedService<T>(variant);
    }

    // Runs the action and goes back to the page: "?result=saved" if it worked, "?error=..." with the
    // readable message if a business rule rejected it.
    private static async Task<IResult> RunAndReturnAsync(string page, Func<Task> action)
    {
        try
        {
            await action();
            return Results.LocalRedirect($"{page}?result=saved");
        }
        catch (BusinessRuleException ex)
        {
            return Results.LocalRedirect($"{page}?error={Uri.EscapeDataString(ex.Message)}");
        }
        catch (KeyNotFoundException)
        {
            return Results.LocalRedirect($"{page}?error={Uri.EscapeDataString("Operation not possible: the document does not exist or is not yours.")}");
        }
    }
}
