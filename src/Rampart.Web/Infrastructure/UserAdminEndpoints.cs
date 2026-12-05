using Rampart.Web.Auth;
using Rampart.Web.Lab;
using Microsoft.AspNetCore.Mvc;

namespace Rampart.Web.Infrastructure;

// The actions of the /users page, reserved for administrators.
public static class UserAdminEndpoints
{
    public sealed class ActiveForm
    {
        public bool IsActive { get; set; }
    }

    public static void MapUserAdminEndpoints(this IEndpointRouteBuilder app)
    {
        // Activates or deactivates a user. In Lab case 3.2, Anna Reed deactivates Lumen Optics
        // while it is signed in. [FromForm] triggers the antiforgery token check.
        app.MapPost("/users/{userId:int}/active", async (int userId, [FromForm] ActiveForm form,
            HttpContext http, UserStore users, ILoggerFactory loggerFactory) =>
        {
            // An administrator cannot deactivate themselves: they would be locked out.
            if (http.User.GetUserId() == userId) return Results.LocalRedirect("/users");

            await users.SetActiveAsync(userId, form.IsActive);

            // Case 14.2 (sensitive action not tracked): during the trial, when a user is deactivated the
            // secure version leaves an audit entry, the vulnerable one leaves nothing.
            var trial = new LabTrialState(ActiveTrial.Parse(http.Request.Cookies[ActiveTrial.CookieName]));
            if (!form.IsActive && trial.Current is { Chapter: 14, CaseSlug: "missing-audit" })
            {
                string actor = http.User.GetDisplayName();
                if (trial.VariantFor(14, "missing-audit") == CodeVariant.Vulnerable)
                    Chapters.Ch14.Vulnerable.LoggingApi.LogDeactivation(
                        loggerFactory.CreateLogger("Rampart.Ch14.Vulnerable"), actor, userId);
                else
                    Chapters.Ch14.Secure.LoggingApi.LogDeactivation(
                        loggerFactory.CreateLogger("Rampart.Ch14.Secure"), actor, userId);
            }

            return Results.LocalRedirect("/users");
        }).RequireAuthorization(p => p.RequireRole("Admin"));
    }
}
