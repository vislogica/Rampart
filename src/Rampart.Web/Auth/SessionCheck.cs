using Rampart.Web.Lab;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace Rampart.Web.Auth;

// On every request with the session cookie, ASP.NET Core asks here whether the cookie is still valid
// (OnValidatePrincipal event, registered in Program.cs). The decision is made by the chapter 3
// code (case 3.2): outside a trial it is always the secure version.
public static class SessionCheck
{
    public static async Task ValidateAsync(CookieValidatePrincipalContext context)
    {
        if (context.Principal is null) return;

        var trial = new LabTrialState(ActiveTrial.Parse(context.Request.Cookies[ActiveTrial.CookieName]));
        var services = context.HttpContext.RequestServices;
        bool isValid = trial.VariantFor(3, "stale-session") == CodeVariant.Vulnerable
            ? await services.GetRequiredService<Chapters.Ch03.Vulnerable.SessionValidator>().IsStillValidAsync(context.Principal)
            : await services.GetRequiredService<Chapters.Ch03.Secure.SessionValidator>().IsStillValidAsync(context.Principal);

        // Session no longer valid: the request goes on as if the user were not signed in,
        // and the cookie is deleted.
        if (!isValid)
        {
            context.RejectPrincipal();
            await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        }
    }
}
