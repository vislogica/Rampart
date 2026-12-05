using Rampart.Web.Auth;
using Rampart.Web.Components;
using Rampart.Web.Data;
using Rampart.Web.Infrastructure;
using Rampart.Web.Lab;
using Microsoft.AspNetCore.Authentication.Cookies;
using MudBlazor.Services;

// Rampart is an American English app: dates, numbers and amounts always use the US format,
// regardless of the language of the computer it runs on.
System.Globalization.CultureInfo.DefaultThreadCurrentCulture = System.Globalization.CultureInfo.GetCultureInfo("en-US");
System.Globalization.CultureInfo.DefaultThreadCurrentUICulture = System.Globalization.CultureInfo.GetCultureInfo("en-US");

var builder = WebApplication.CreateBuilder(args);

// In-memory log, shown on the "Log" page.
var logStore = new InMemoryLogStore();
builder.Services.AddSingleton(logStore);
builder.Logging.AddProvider(new InMemoryLoggerProvider(logStore));

builder.Services.AddRazorComponents().AddInteractiveServerComponents();
if (builder.Environment.IsDevelopment())
{
    // Only for debugger sessions: while the program is paused on a breakpoint the server does not
    // answer, and without a longer wait the page would disconnect after 30 seconds.
    // It goes together with the browser timeout set in Components/App.razor.
    builder.Services.AddSignalR(options => options.ClientTimeoutInterval = TimeSpan.FromMinutes(10));
}
builder.Services.AddMudServices();

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/login";
        options.AccessDeniedPath = "/access-denied";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.Cookie.Name = "Rampart.Auth";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        // On every request we check that the session is still valid (chapter 3, case 3.2).
        options.Events.OnValidatePrincipal = SessionCheck.ValidateAsync;
    });
builder.Services.AddAuthorizationBuilder()
    .AddPolicy(Policies.Staff, p => p.RequireRole("Admin", "Operator"))
    .AddPolicy(Policies.Customer, p => p.RequireRole("Customer"))
    // Every page and every endpoint requires a signed-in user, except where AllowAnonymous says otherwise.
    .SetFallbackPolicy(new Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser().Build());
builder.Services.AddCascadingAuthenticationState();

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<DbConnectionFactory>();
builder.Services.AddSingleton<DatabaseInitializer>();
builder.Services.AddSingleton<RampartQueries>();
builder.Services.AddSingleton<UserStore>();
builder.Services.AddSingleton<FakeMailbox>();
builder.Services.AddSingleton<IEmailSender>(sp => sp.GetRequiredService<FakeMailbox>());
builder.Services.AddRampartLab();

var app = builder.Build();

await app.Services.GetRequiredService<DatabaseInitializer>().EnsureCreatedAsync();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/error", createScopeForErrors: true);
    app.UseHsts();
}
app.UseHttpsRedirection();
// Whether pages can be shown inside other sites (chapter 4, case 4.1).
app.UseFrameProtection();

app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

app.MapStaticAssets().AllowAnonymous();
app.MapAuthEndpoints();
app.MapPortalEndpoints();
app.MapUserAdminEndpoints();
app.MapRampartLab();
app.MapRazorComponents<App>().AddInteractiveServerRenderMode()
    // The channel of the interactive circuit (/_blazor) must open for anonymous visitors too:
    // the Lab pages are public. The application pages stay protected by their own rules,
    // checked both by the server and by AuthorizeRouteView.
    .Add(endpoint =>
    {
        if (endpoint is RouteEndpointBuilder route && route.RoutePattern.RawText?.StartsWith("/_blazor") == true)
            endpoint.Metadata.Add(new Microsoft.AspNetCore.Authorization.AllowAnonymousAttribute());
    });

app.Run();

// Used by the integration tests (WebApplicationFactory<Program>).
public partial class Program;
