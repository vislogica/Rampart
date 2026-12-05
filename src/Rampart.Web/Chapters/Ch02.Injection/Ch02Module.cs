using Rampart.Web.Lab;

namespace Rampart.Web.Chapters.Ch02;

// Chapter 2 — Injection.
// Both cases are tried by hand inside the application, on the real pages:
//   case 2.1  /portal?search=...        (Components/Pages/Portal.razor)
//   case 2.2  /orders/{number}          (Components/Pages/StaffOrder.razor; the note is written
//                                       in the portal, in Components/Pages/PortalOrder.razor)
// The pages call the vulnerable or the secure version depending on the trial in progress.
public sealed class Ch02Module : ILabChapterModule
{
    public int Chapter => 2;

    public void AddServices(IServiceCollection services)
    {
        services.AddSingleton<ILabCase, Scenarios.SqlInjectionCase>();
        services.AddSingleton<ILabCase, Scenarios.XssCase>();

        services.AddSingleton<Vulnerable.OrderSearchReader>();
        services.AddSingleton<Secure.OrderSearchReader>();
        services.AddSingleton<Vulnerable.OrderNoteRenderer>();
        services.AddSingleton<Secure.OrderNoteRenderer>();
    }

    // No dedicated address: the chapter uses the application pages.
    public void MapEndpoints(IEndpointRouteBuilder app)
    {
    }
}
