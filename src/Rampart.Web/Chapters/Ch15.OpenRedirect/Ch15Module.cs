using Rampart.Web.Lab;

namespace Rampart.Web.Chapters.Ch15;

// Chapter 15 — Open redirect and the Host header.
//   case 15.1  the real Rampart sign-in (/auth/login): after sign-in, where you go back to is decided by
//              the chapter code, chosen by the trial cookie (see AuthEndpoints);
//   case 15.2  "Forgot your password?" (POST /forgot-password), registered once per version.
// The attacker's pages (bait email, panel, fake pages) live in Attacker/.
public sealed class Ch15Module : ILabChapterModule
{
    public int Chapter => 15;

    public void AddServices(IServiceCollection services)
    {
        services.AddSingleton<ILabCase, Scenarios.OpenRedirectCase>();
        services.AddSingleton<ILabCase, Scenarios.HostHeaderCase>();
        services.AddHttpClient(Attacker.AttackerPages.HttpClientName)
            .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
            {
                // The localhost development certificate: the attacker calls Rampart without verifying it.
                ServerCertificateCustomValidationCallback = HttpClientHandler.DangerousAcceptAnyServerCertificateValidator,
                UseCookies = false,
                AllowAutoRedirect = false,
            });
    }

    public void MapEndpoints(IEndpointRouteBuilder app)
    {
        Vulnerable.RedirectApi.MapForgotPassword(
            app.MapTrialVariant(Chapter, "host-header", CodeVariant.Vulnerable).MapGroup("").AllowAnonymous());
        Secure.RedirectApi.MapForgotPassword(
            app.MapTrialVariant(Chapter, "host-header", CodeVariant.Secure).MapGroup("").AllowAnonymous());

        Attacker.AttackerPages.Map(app);
    }
}
