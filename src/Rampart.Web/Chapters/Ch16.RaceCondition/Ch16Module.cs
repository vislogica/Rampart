using Rampart.Web.Auth;
using Rampart.Web.Data;
using Rampart.Web.Lab;
using Microsoft.AspNetCore.Mvc;

namespace Rampart.Web.Chapters.Ch16;

// Chapter 16 — Race conditions.
//   case 16.1  "Apply coupon" in the detail of a customer portal order;
//   case 16.2  "Create invoice" in the detail of a business app order.
// The code of the two versions lives in Vulnerable/ and Secure/; here are the button actions, which
// choose the version from the trial cookie (outside a trial, the secure one).
public sealed class Ch16Module : ILabChapterModule
{
    public int Chapter => 16;

    public void AddServices(IServiceCollection services)
    {
        services.AddSingleton<ILabCase, Scenarios.CouponReuseCase>();
        services.AddSingleton<ILabCase, Scenarios.DoubleInvoiceCase>();
    }

    public void MapEndpoints(IEndpointRouteBuilder app)
    {
        // 16.1 The customer applies a coupon to their draft order.
        app.MapPost("/portal/orders/{orderId:int}/coupon", async (int orderId, [FromForm] CouponForm form,
            HttpContext http, DbConnectionFactory factory) =>
        {
            int? customerId = http.User.GetCustomerId();
            string code = (form.Code ?? "").Trim().ToUpperInvariant();
            await using var connection = await Ch16Shared.OpenAsync(factory);
            bool redeemed = Variant(http, "coupon-reuse") == CodeVariant.Vulnerable
                ? await Vulnerable.RaceApi.RedeemCouponAsync(connection, code, orderId)
                : await Secure.RaceApi.RedeemCouponAsync(connection, code, orderId);
            if (!redeemed)
                return Results.LocalRedirect($"/portal/orders/{orderId}?coupon-error={Uri.EscapeDataString($"The coupon {code} is not valid or has already been used.")}");
            await Ch16Shared.AddDiscountLineAsync(connection, code, orderId);
            return Results.LocalRedirect($"/portal/orders/{orderId}?coupon={Uri.EscapeDataString(code)}");
        }).RequireAuthorization(Policies.Customer);

        // 16.2 The operator creates an order's invoice. IFormCollection triggers the antiforgery token check.
        app.MapPost("/orders/{orderId:int}/invoice", async (int orderId, IFormCollection _, HttpContext http, DbConnectionFactory factory) =>
        {
            await using var connection = await Ch16Shared.OpenAsync(factory);
            bool created = Variant(http, "double-invoice") == CodeVariant.Vulnerable
                ? await Vulnerable.RaceApi.CreateInvoiceAsync(connection, orderId)
                : await Secure.RaceApi.CreateInvoiceAsync(connection, orderId);
            return created
                ? Results.LocalRedirect($"/orders/{orderId}?invoice=created")
                : Results.LocalRedirect($"/orders/{orderId}?invoice-error={Uri.EscapeDataString("The order already has an invoice.")}");
        }).RequireAuthorization(Policies.Staff);
    }

    private CodeVariant Variant(HttpContext http, string caseSlug) =>
        new LabTrialState(ActiveTrial.Parse(http.Request.Cookies[ActiveTrial.CookieName])).VariantFor(Chapter, caseSlug);
}
