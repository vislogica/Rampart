using Rampart.Web.Domain;
using Rampart.Web.Lab;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Rampart.Web.Auth;

// Sign-in and sign-out. The username and password check is done by the chapter 3 code (case 3.1):
// outside a trial it is always the secure version. Where you go after sign-in, during the trial
// of case 15.1, is decided by the chapter 15 code.
public static class AuthEndpoints
{
    public sealed class LoginForm
    {
        public string? Username { get; set; }
        public string? Password { get; set; }
        public string? ReturnUrl { get; set; }
    }

    public static void MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var auth = app.MapGroup("/auth").AllowAnonymous();

        // [FromForm] triggers the automatic antiforgery token check.
        auth.MapPost("/login", async ([FromForm] LoginForm form, HttpContext http,
            Chapters.Ch03.Vulnerable.LoginChecker vulnerableChecker, Chapters.Ch03.Secure.LoginChecker secureChecker,
            ILogger<LoginForm> logger, ILoggerFactory loggerFactory) =>
        {
            // The Lab decides which version of the code checks the password (case 3.1):
            // outside a trial it is always the secure one, which locks after 5 failures.
            var trial = new LabTrialState(ActiveTrial.Parse(http.Request.Cookies[ActiveTrial.CookieName]));

            // Case 14.1 (secrets in the log): during the trial, the real sign-in logs the sign-in
            // attempt. The vulnerable version puts the plain-text password in it.
            if (trial.Current is { Chapter: 14, CaseSlug: "secrets-in-log" })
            {
                if (trial.VariantFor(14, "secrets-in-log") == CodeVariant.Vulnerable)
                    Chapters.Ch14.Vulnerable.LoggingApi.LogLoginAttempt(
                        loggerFactory.CreateLogger("Rampart.Ch14.Vulnerable"), form.Username ?? "", form.Password ?? "");
                else
                    Chapters.Ch14.Secure.LoggingApi.LogLoginAttempt(
                        loggerFactory.CreateLogger("Rampart.Ch14.Secure"),
                        new Chapters.Ch14.LoginAttemptRequest(form.Username ?? "", form.Password ?? ""));
            }

            var checker = trial.VariantFor(3, "brute-force") == CodeVariant.Vulnerable
                ? (Func<string, string, Task<Chapters.Ch03.LoginResult>>)vulnerableChecker.CheckAsync
                : secureChecker.CheckAsync;
            var result = await checker(form.Username ?? "", form.Password ?? "");

            // Only a code reaches the sign-in page: the message text is fixed.
            var returnUrl = Uri.EscapeDataString(SafeReturnUrl(form.ReturnUrl));
            if (result.TooManyAttempts)
            {
                logger.LogWarning("Sign-in locked after too many attempts: user {Username}.", Sanitize(form.Username));
                return Results.LocalRedirect($"/login?error=2&returnUrl={returnUrl}");
            }
            if (result.User is not { } user)
            {
                logger.LogWarning("Sign-in failed for user {Username}.", Sanitize(form.Username));
                return Results.LocalRedirect($"/login?error=1&returnUrl={returnUrl}");
            }

            await http.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
                RampartClaims.CreatePrincipal(user, CookieAuthenticationDefaults.AuthenticationScheme));
            logger.LogInformation("Sign-in succeeded for user {Username}.", user.Username);

            // Case 15.1 (open redirect): during the trial, the return after sign-in is handled by the
            // version of the chapter 15 code chosen by the trial cookie.
            if (trial.Current is { Chapter: 15, CaseSlug: "open-redirect" })
            {
                return trial.VariantFor(15, "open-redirect") == CodeVariant.Vulnerable
                    ? Chapters.Ch15.Vulnerable.RedirectApi.RedirectAfterLogin(form.ReturnUrl)
                    : Chapters.Ch15.Secure.RedirectApi.RedirectAfterLogin(form.ReturnUrl);
            }
            return Results.LocalRedirect(SafeReturnUrl(form.ReturnUrl));
        });

        // Sign-out is a form with an antiforgery token too: another site cannot trigger it.
        auth.MapPost("/logout", async (IFormCollection _, HttpContext http) =>
        {
            await http.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return Results.LocalRedirect("/login");
        });
    }

    // Dummy hash: if the user does not exist the check still runs, so the response time
    // does not reveal which usernames exist (chapter 3).
    private static readonly string DummyHash = new PasswordHasher<AppUser>().HashPassword(new AppUser(), "dummy-password");

    public static bool VerifyPassword(AppUser? user, string password)
    {
        var hasher = new PasswordHasher<AppUser>();
        var hash = user is { IsActive: true } ? user.PasswordHash : DummyHash;
        var result = hasher.VerifyHashedPassword(user ?? new AppUser(), hash, password);
        return user is { IsActive: true } && result != PasswordVerificationResult.Failed;
    }

    // Accepts only local addresses of the application (chapter 15, open redirect).
    public static string SafeReturnUrl(string? returnUrl) =>
        !string.IsNullOrEmpty(returnUrl) && returnUrl.StartsWith('/')
            && !returnUrl.StartsWith("//") && !returnUrl.StartsWith("/\\")
            ? returnUrl
            : "/";

    // Strips line breaks before writing to the log (chapter 2, log injection).
    private static string Sanitize(string? value) =>
        (value ?? "").Replace("\r", "").Replace("\n", "");
}
