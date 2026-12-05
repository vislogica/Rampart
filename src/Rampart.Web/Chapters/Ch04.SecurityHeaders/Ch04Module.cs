using Rampart.Web.Lab;

namespace Rampart.Web.Chapters.Ch04;

// Chapter 4 — Configuration and security headers.
// Both cases are tried by hand inside the application, on the real pages:
//   case 4.1  the "Users" page /users, framed by the attacker's site (port 5002).
//             The frame headers are written in Infrastructure/FrameProtection.cs.
//   case 4.2  the portal summary /portal/api/status, read by the attacker's site.
//             The CORS permission is written in Infrastructure/PortalEndpoints.cs.
// The code calls the vulnerable or the secure version depending on the trial in progress.
public sealed class Ch04Module : ILabChapterModule
{
    public int Chapter => 4;

    public void AddServices(IServiceCollection services)
    {
        services.AddSingleton<ILabCase, Scenarios.ClickjackingCase>();
        services.AddSingleton<ILabCase, Scenarios.OpenCorsCase>();
    }

    // No dedicated addresses in the application. Only the "attacker's site" is mounted, served
    // on port 5002 (see Attacker/AttackerSite.cs), used by the hands-on trials of both cases.
    public void MapEndpoints(IEndpointRouteBuilder app)
    {
        Attacker.AttackerSite.Map(app);
    }
}
