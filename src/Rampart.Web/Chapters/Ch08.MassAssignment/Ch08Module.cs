using Rampart.Web.Auth;
using Rampart.Web.Chapters.Ch08.Scenarios;
using Rampart.Web.Data;
using Rampart.Web.Lab;
using Microsoft.EntityFrameworkCore;

namespace Rampart.Web.Chapters.Ch08;

// Chapter 8 — Mass assignment and overposting.
// The addresses are the application's real ones, registered once per version:
//   /account/profile                     → Vulnerable.ProfileApi   or Secure.ProfileApi
//   /portal/api/orders/{orderId}/lines   → Vulnerable.OrderLineApi or Secure.OrderLineApi
// The version chosen by the trial cookie answers; outside a trial, the secure one.
// The reader sends the profile (8.1) again from the browser console; the order line (8.2) comes
// from the "Confirm" form of the /portal/cart page.
public sealed class Ch08Module : ILabChapterModule
{
    public int Chapter => 8;

    public void AddServices(IServiceCollection services)
    {
        services.AddDbContext<Ch08DbContext>((sp, options) =>
            options.UseSqlite(sp.GetRequiredService<DbConnectionFactory>().ConnectionString));

        services.AddSingleton<ILabCase, RoleEscalationCase>();
        services.AddSingleton<ILabCase, ClientPriceCase>();
    }

    public void MapEndpoints(IEndpointRouteBuilder app)
    {
        // 8.1 The profile belongs to every signed-in user.
        Vulnerable.ProfileApi.Map(app.MapTrialVariant(Chapter, "role-escalation", CodeVariant.Vulnerable)
            .MapGroup("/account").RequireAuthorization());
        Secure.ProfileApi.Map(app.MapTrialVariant(Chapter, "role-escalation", CodeVariant.Secure)
            .MapGroup("/account").RequireAuthorization());

        // 8.2 Order lines belong to the customer portal.
        Vulnerable.OrderLineApi.Map(app.MapTrialVariant(Chapter, "client-price", CodeVariant.Vulnerable)
            .MapGroup("/portal/api").RequireAuthorization(Policies.Customer));
        Secure.OrderLineApi.Map(app.MapTrialVariant(Chapter, "client-price", CodeVariant.Secure)
            .MapGroup("/portal/api").RequireAuthorization(Policies.Customer));
    }
}
