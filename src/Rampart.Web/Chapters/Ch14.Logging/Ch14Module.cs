using Rampart.Web.Lab;

namespace Rampart.Web.Chapters.Ch14;

// Chapter 14 — Logging and monitoring.
// There are no addresses of its own here: both cases are tried with the application's real pages.
//   14.1 (secrets in the log): the real sign-in form logs the sign-in attempt
//        (with the password in the vulnerable version) — see Auth/AuthEndpoints.
//   14.2 (untracked action): the "Deactivate" button of the Users page leaves an audit entry
//        or not — see Infrastructure/UserAdminEndpoints.
// In both, the chapter code (LoggingApi) is called during the trial; the loggers
// have the "Rampart.Ch14..." category, so the messages show up on the "Log" page.
public sealed class Ch14Module : ILabChapterModule
{
    public int Chapter => 14;

    public void AddServices(IServiceCollection services)
    {
        services.AddSingleton<ILabCase, Scenarios.SecretsInLogCase>();
        services.AddSingleton<ILabCase, Scenarios.MissingAuditCase>();
    }

    public void MapEndpoints(IEndpointRouteBuilder app) { }
}
