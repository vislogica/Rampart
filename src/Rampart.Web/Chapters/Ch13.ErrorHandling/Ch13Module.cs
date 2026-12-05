using Rampart.Web.Lab;

namespace Rampart.Web.Chapters.Ch13;

// Chapter 13 — Handling errors and exceptions.
// The addresses are the application's real ones, registered once per version; the one chosen
// by the trial cookie answers, outside a trial the secure one:
//   POST /invoices/issue         "Issue the invoice", edit page of a draft (case 13.1)
//   GET  /orders/{id}/note       the order's private note, from the order page (case 13.2)
// 13.1 shows an error that reveals too much, 13.2 an error that opens the door.
public sealed class Ch13Module : ILabChapterModule
{
    public int Chapter => 13;

    public void AddServices(IServiceCollection services)
    {
        services.AddSingleton<ILabCase, Scenarios.ErrorDetailsCase>();
        services.AddSingleton<ILabCase, Scenarios.FailOpenCase>();
    }

    public void MapEndpoints(IEndpointRouteBuilder app)
    {
        var logger = app.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("Ch13.ErrorHandling");

        // 13.1 An error that reveals too much.
        Vulnerable.ErrorHandlingApi.MapIssue(
            app.MapTrialVariant(Chapter, "error-details", CodeVariant.Vulnerable).MapGroup("").RequireAuthorization());
        Secure.ErrorHandlingApi.MapIssue(
            app.MapTrialVariant(Chapter, "error-details", CodeVariant.Secure).MapGroup("").RequireAuthorization(), logger);

        // 13.2 An error that opens the door.
        Vulnerable.ErrorHandlingApi.MapNote(
            app.MapTrialVariant(Chapter, "fail-open", CodeVariant.Vulnerable).MapGroup("").RequireAuthorization());
        Secure.ErrorHandlingApi.MapNote(
            app.MapTrialVariant(Chapter, "fail-open", CodeVariant.Secure).MapGroup("").RequireAuthorization(), logger);
    }
}
