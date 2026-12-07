using Rampart.Web.Auth;
using Rampart.Web.Domain;
using Rampart.Web.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace Rampart.Web.Chapters.Ch15.Vulnerable;

// VULNERABLE VERSION. Deliberately insecure code, for the Lab only.
public static class RedirectApi
{
    #region book: open-redirect-vulnerable
    // Case 15.1. The Rampart sign-in, after checking username and password, sends the user back
    // to the page they wanted to open: ReturnUrl, the hidden field of the sign-in form.
    // Here you go back to ReturnUrl as is, even if it leads outside the site.
    public static IResult RedirectAfterLogin(string? returnUrl)
    {
        // STEP 1: no return address: go to the home page.
        string target = returnUrl ?? "/";

        // STEP 2: send the browser to the return address, whatever it is.
        // With ReturnUrl = https://localhost:5002/session-expired the user leaves Rampart.
        IResult response = Results.Redirect(target);
        return response;
    }
    #endregion

    public static void MapForgotPassword(RouteGroupBuilder group)
    {
        #region book: host-header-vulnerable
        // Case 15.2. The reset link is built with the host name taken from the request
        // (here the X-Forwarded-Host header). An attacker forges it and the link, in
        // a genuine email, points to their server.
        group.MapPost("/forgot-password", async ([FromForm] ForgotPasswordForm form, HttpRequest http,
            UserStore users, IEmailSender mail) =>
        {
            // STEP 1: look up the user. If the user does not exist, the response is the same, so as not to
            // reveal which usernames exist.
            AppUser? user = await users.FindByUsernameAsync(form.Username ?? "");
            if (user is null)
            {
                return Results.LocalRedirect("/lost-password?sent=1");
            }

            // STEP 2: the site name is taken from the request: first from X-Forwarded-Host, which
            // the attacker can write however they like, otherwise from the Host header.
            string? forwardedHost = http.Headers["X-Forwarded-Host"].FirstOrDefault();
            string host = forwardedHost ?? http.Host.Value!;

            // STEP 3: the reset link points to that site, even if it is the attacker's.
            string link = $"https://{host}/reset-password?token={Guid.NewGuid():N}";

            // STEP 4: the email really comes from Rampart, so the user trusts it and clicks.
            string body = $"Hi {user.DisplayName},\n\nTo reset your password, open this link:\n{link}";
            await mail.SendAsync(user.Email, "Reset your password", body);
            return Results.LocalRedirect("/lost-password?sent=1");
        }).DisableAntiforgery();
        #endregion
    }
}
