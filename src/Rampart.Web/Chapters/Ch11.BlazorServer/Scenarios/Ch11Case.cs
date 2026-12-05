using Rampart.Web.Auth;
using Rampart.Web.Lab;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Components.Authorization;

namespace Rampart.Web.Chapters.Ch11.Scenarios;

// Common base of the chapter 11 cases.
public abstract class Ch11Case : LabCaseBase
{
    public override int Chapter => 11;
    public override string Owasp => "OWASP A01:2025 Broken Access Control";
    public override string Iso27001 => "8.27, 8.28";
    public override string TestClass => "tests/Rampart.Tests/Ch11/Ch11BlazorServerTests.cs";

    // To the services, a Blazor Server circuit is a dependency injection scope with its own
    // signed-in user. The Lab opens one per user, as two browsers would.
    protected static async Task<AsyncServiceScope> OpenCircuitAsync(LabContext context, string username)
    {
        var scope = context.Services.GetRequiredService<IServiceScopeFactory>().CreateAsyncScope();
        var user = await scope.ServiceProvider.GetRequiredService<UserStore>().FindByUsernameAsync(username)
                   ?? throw new InvalidOperationException($"User {username} not found.");
        var principal = RampartClaims.CreatePrincipal(user, CookieAuthenticationDefaults.AuthenticationScheme);
        var authentication = (IHostEnvironmentAuthenticationStateProvider)
            scope.ServiceProvider.GetRequiredService<AuthenticationStateProvider>();
        authentication.SetAuthenticationState(Task.FromResult(new AuthenticationState(principal)));
        return scope;
    }

    protected static async Task<System.Security.Claims.ClaimsPrincipal> CurrentUserAsync(IServiceProvider circuit) =>
        (await circuit.GetRequiredService<AuthenticationStateProvider>().GetAuthenticationStateAsync()).User;
}
