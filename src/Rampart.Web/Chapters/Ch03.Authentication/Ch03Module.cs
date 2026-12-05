using Rampart.Web.Auth;
using Rampart.Web.Data;
using Rampart.Web.Lab;

namespace Rampart.Web.Chapters.Ch03;

// Chapter 3 — Authentication and sessions.
// Both cases are tried by hand inside the application, on the real pages:
//   case 3.1  the sign-in page /login  (the form posts to /auth/login, Auth/AuthEndpoints.cs)
//   case 3.2  every page, after the administrator has deactivated the user in /users
//             (the cookie is checked again in Auth/SessionCheck.cs)
// The code calls the vulnerable or the secure version depending on the trial in progress.
public sealed class Ch03Module : ILabChapterModule
{
    public int Chapter => 3;

    public void AddServices(IServiceCollection services)
    {
        services.AddSingleton<ILabCase, Scenarios.BruteForceCase>();
        services.AddSingleton<ILabCase, Scenarios.StaleSessionCase>();

        services.AddSingleton<LoginThrottle>();
        services.AddSingleton<ILabStateReset, LoginThrottleReset>();
        services.AddSingleton<ILabStateReset, DemoUsersReactivation>();
        services.AddSingleton<Vulnerable.LoginChecker>();
        services.AddSingleton<Secure.LoginChecker>();
        services.AddSingleton<Vulnerable.SessionValidator>();
        services.AddSingleton<Secure.SessionValidator>();
    }

    // No dedicated address: the chapter uses the application pages.
    public void MapEndpoints(IEndpointRouteBuilder app)
    {
    }

    // On every trial the failures of the demo users are cleared: a name locked in the
    // case 3.1 trial must not stay locked in the next trial.
    private sealed class LoginThrottleReset(LoginThrottle throttle) : ILabStateReset
    {
        public Task ResetAsync()
        {
            foreach (var user in SeedData.Users)
                throttle.Reset(user.Username);
            return Task.CompletedTask;
        }
    }

    // On every trial the demo users are reactivated: after the vulnerable version of case 3.2
    // Lumen Optics is deactivated, and without this it could not sign in to the next trial.
    private sealed class DemoUsersReactivation(UserStore users) : ILabStateReset
    {
        public async Task ResetAsync()
        {
            foreach (var user in await users.GetAllAsync())
                if (!user.IsActive && SeedData.Users.Any(u => u.Username == user.Username))
                    await users.SetActiveAsync(user.Id, true);
        }
    }
}
