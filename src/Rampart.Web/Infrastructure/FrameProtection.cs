using Rampart.Web.Lab;

namespace Rampart.Web.Infrastructure;

// The headers that tell the browser whether a Rampart response may be shown inside another
// site, in a frame (chapter 4, case 4.1). They are written just before each response is sent,
// after the ones ASP.NET Core adds on its own. The decision is made by the chapter 4 code:
// outside a trial it is always the secure version.
public static class FrameProtection
{
    public static IApplicationBuilder UseFrameProtection(this IApplicationBuilder app) =>
        app.Use(async (http, next) =>
        {
            http.Response.OnStarting(() =>
            {
                var trial = new LabTrialState(ActiveTrial.Parse(http.Request.Cookies[ActiveTrial.CookieName]));
                if (trial.VariantFor(4, "clickjacking") == CodeVariant.Vulnerable)
                    Chapters.Ch04.Vulnerable.FrameHeaders.Apply(http.Response);
                else
                    Chapters.Ch04.Secure.FrameHeaders.Apply(http.Response);
                return Task.CompletedTask;
            });
            await next();
        });
}
