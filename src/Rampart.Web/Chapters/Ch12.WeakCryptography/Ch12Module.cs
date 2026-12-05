using Rampart.Web.Lab;

namespace Rampart.Web.Chapters.Ch12;

// Chapter 12 — Weak cryptography.
// The actions are the real ones of the /users page, reserved for administrators, registered once
// per version; the one chosen by the trial cookie answers, outside a trial the secure one:
//   POST /users/new              "Add a user"                    (case 12.1, weak hash)
//   POST /users/reset-password   "Send the reset code"           (case 12.2, predictable code)
// The result is seen on the "Database view" page (the password fingerprints) and in the
// "Fake mailbox" (the codes that reached the users).
public sealed class Ch12Module : ILabChapterModule
{
    public int Chapter => 12;

    public void AddServices(IServiceCollection services)
    {
        services.AddSingleton<Ch12Users>();
        services.AddSingleton<ILabCase, Scenarios.WeakHashCase>();
        services.AddSingleton<ILabCase, Scenarios.PredictableTokenCase>();
    }

    public void MapEndpoints(IEndpointRouteBuilder app)
    {
        // 12.1 Password with a weak hash.
        Vulnerable.PasswordApi.MapCreateUser(
            app.MapTrialVariant(Chapter, "weak-hash", CodeVariant.Vulnerable).MapGroup("").RequireAuthorization(p => p.RequireRole("Admin")));
        Secure.PasswordApi.MapCreateUser(
            app.MapTrialVariant(Chapter, "weak-hash", CodeVariant.Secure).MapGroup("").RequireAuthorization(p => p.RequireRole("Admin")));

        // 12.2 Predictable reset code.
        Vulnerable.PasswordApi.MapSendResetCodes(
            app.MapTrialVariant(Chapter, "predictable-token", CodeVariant.Vulnerable).MapGroup("").RequireAuthorization(p => p.RequireRole("Admin")));
        Secure.PasswordApi.MapSendResetCodes(
            app.MapTrialVariant(Chapter, "predictable-token", CodeVariant.Secure).MapGroup("").RequireAuthorization(p => p.RequireRole("Admin")));
    }
}
