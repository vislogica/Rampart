using Rampart.Web.Auth;
using Rampart.Web.Lab;

namespace Rampart.Web.Chapters.Ch10;

// Chapter 10 — Resource consumption and denial of service.
// The addresses are the application's real ones, registered once per version; the one chosen
// by the trial cookie answers, outside a trial the secure one:
//   POST /documents/check-image   "Check an image", Documents page   (case 10.1)
//   POST /notes/validate          "Check text", Documents page       (case 10.2)
//   GET  /orders/export?count=N   "Export to ZIP", Orders page       (case 10.3)
// The three cases are tried from the page forms; the page shows the effect (memory, time, size).
public sealed class Ch10Module : ILabChapterModule
{
    public int Chapter => 10;

    public void AddServices(IServiceCollection services)
    {
        services.AddSingleton<ILabCase, Scenarios.HugeImageCase>();
        services.AddSingleton<ILabCase, Scenarios.SlowRegexCase>();
        services.AddSingleton<ILabCase, Scenarios.UnboundedExportCase>();
    }

    public void MapEndpoints(IEndpointRouteBuilder app)
    {
        Map(app, "huge-image", Vulnerable.ToolsApi.MapCheckImage, Secure.ToolsApi.MapCheckImage);
        Map(app, "slow-regex", Vulnerable.ToolsApi.MapValidate, Secure.ToolsApi.MapValidate);
        Map(app, "unbounded-export", Vulnerable.ToolsApi.MapExport, Secure.ToolsApi.MapExport);

        // The case 10.1 test file, to download and then upload with "Check an image".
        app.MapGet("/lab/file/huge-image.png", () =>
                Results.File(Ch10Header.PngHeader(5000, 5000), "image/png", "huge-image.png"))
            .RequireAuthorization(Policies.Staff);
    }

    private void Map(IEndpointRouteBuilder app, string caseSlug,
        Action<RouteGroupBuilder> vulnerable, Action<RouteGroupBuilder> secure)
    {
        vulnerable(app.MapTrialVariant(Chapter, caseSlug, CodeVariant.Vulnerable).MapGroup("").RequireAuthorization(Policies.Staff));
        secure(app.MapTrialVariant(Chapter, caseSlug, CodeVariant.Secure).MapGroup("").RequireAuthorization(Policies.Staff));
    }
}
