using Rampart.Web.Lab;

namespace Rampart.Web.Chapters.Ch01;

// Chapter 1 — Access control.
// Both cases are tried by hand inside the application, on the real pages:
//   case 1.1  /portal/orders/{number}  (Components/Pages/PortalOrder.razor)
//   case 1.2  /customers               (Components/Pages/Customers.razor)
// The pages call the vulnerable or the secure version depending on the trial in progress.
public sealed class Ch01Module : ILabChapterModule
{
    public int Chapter => 1;

    public void AddServices(IServiceCollection services)
    {
        services.AddSingleton<ILabCase, Scenarios.IdorCase>();
        services.AddSingleton<ILabCase, Scenarios.FunctionLevelCase>();

        services.AddSingleton<Vulnerable.OrderDetailReader>();
        services.AddSingleton<Secure.OrderDetailReader>();
        services.AddSingleton<Vulnerable.CustomerListReader>();
        services.AddSingleton<Secure.CustomerListReader>();
    }

    // No dedicated address: the chapter uses the application pages.
    public void MapEndpoints(IEndpointRouteBuilder app)
    {
    }
}
