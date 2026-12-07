using Rampart.Web.Auth;
using Rampart.Web.Domain;
using Rampart.Web.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace Rampart.Web.Chapters.Ch15.Secure;

// SECURE VERSION.
public static class RedirectApi
{
    #region book: open-redirect-secure
    // Case 15.1. Same sign-in, but after sign-in you go back to ReturnUrl only if it is an address
    // inside the site; otherwise you go to the home page.
    public static IResult RedirectAfterLogin(string? returnUrl)
    {
        // STEP 1: check the return address: if it leaves the site, it becomes the home page "/".
        string safeUrl = SafeReturnUrl(returnUrl);

        // STEP 2: LocalRedirect sends the browser only to addresses inside the site.
        IResult response = Results.LocalRedirect(safeUrl);
        return response;
    }
    #endregion

    public static void MapForgotPassword(RouteGroupBuilder group)
    {
        #region book: host-header-secure
        // Case 15.2. The link is built with the application's official address, set in
        // configuration: what arrives in the request is not used.
        group.MapPost("/forgot-password", async ([FromForm] ForgotPasswordForm form, UserStore users,
            IEmailSender mail, IConfiguration config) =>
        {
            // STEP 1: look up the user. If the user does not exist, the response is the same, so as not to
            // reveal which usernames exist.
            AppUser? user = await users.FindByUsernameAsync(form.Username ?? "");
            if (user is null)
            {
                return Results.LocalRedirect("/lost-password?sent=1");
            }

            // STEP 2: the link is built with the official address, read from configuration
            // (App:PublicUrl), never with the request's.
            string officialUrl = config["App:PublicUrl"]!;
            string link = $"{officialUrl}/reset-password?token={Guid.NewGuid():N}";

            // STEP 3: send the email with the link.
            string body = $"Hi {user.DisplayName},\n\nTo reset your password, open this link:\n{link}";
            await mail.SendAsync(user.Email, "Reset your password", body);
            return Results.LocalRedirect("/lost-password?sent=1");
        }).DisableAntiforgery();
        #endregion
    }

    // Accepts only addresses that stay on the site (they start with "/" but not with "//" or "/\").
    private static string SafeReturnUrl(string? returnUrl)
    {
        // STEP 1: no address: go back to the home page.
        if (string.IsNullOrEmpty(returnUrl))
        {
            return "/";
        }

        // STEP 2: an internal address starts with "/" (for example /orders/5).
        bool startsWithSlash = returnUrl.StartsWith('/');

        // STEP 3: "//site.example" and "/\site.example" look internal, but browsers read them
        // as addresses of another site.
        bool looksLikeOtherSite = returnUrl.StartsWith("//") || returnUrl.StartsWith("/\\");

        bool isInternal = startsWithSlash && !looksLikeOtherSite;
        if (!isInternal)
        {
            return "/";
        }
        return returnUrl;
    }
}
