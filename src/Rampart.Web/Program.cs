using Rampart.Web.Auth;
using Rampart.Web.Components;
using Rampart.Web.Data;
using Rampart.Web.Infrastructure;
using Rampart.Web.Lab;
using Microsoft.AspNetCore.Authentication.Cookies;
using MudBlazor.Services;

var builder = WebApplication.CreateBuilder(args);

// Registro in memoria, mostrato nella pagina "Registro".
var logStore = new InMemoryLogStore();
builder.Services.AddSingleton(logStore);
builder.Logging.AddProvider(new InMemoryLoggerProvider(logStore));

builder.Services.AddRazorComponents().AddInteractiveServerComponents();
if (builder.Environment.IsDevelopment())
{
    // Solo per le prove col debugger: mentre il programma è fermo su un punto di interruzione
    // il server non risponde, e senza un'attesa più lunga la pagina si staccherebbe dopo 30 secondi.
    // Va insieme all'attesa del browser impostata in Components/App.razor.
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
        // A ogni richiesta si controlla che la sessione valga ancora (capitolo 3, caso 3.2).
        options.Events.OnValidatePrincipal = SessionCheck.ValidateAsync;
    });
builder.Services.AddAuthorizationBuilder()
    .AddPolicy(Policies.Staff, p => p.RequireRole("Admin", "Operator"))
    .AddPolicy(Policies.Customer, p => p.RequireRole("Customer"))
    // Ogni pagina e ogni endpoint richiede un utente collegato, salvo dove è scritto AllowAnonymous.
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
// Se le pagine possono essere mostrate dentro altri siti (capitolo 4, caso 4.1).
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
    // Il canale del circuito interattivo (/_blazor) deve aprirsi anche per chi non è entrato:
    // le pagine del Laboratorio sono pubbliche. Le pagine dell'applicazione restano protette
    // dalle loro regole, controllate sia dal server sia da AuthorizeRouteView.
    .Add(endpoint =>
    {
        if (endpoint is RouteEndpointBuilder route && route.RoutePattern.RawText?.StartsWith("/_blazor") == true)
            endpoint.Metadata.Add(new Microsoft.AspNetCore.Authorization.AllowAnonymousAttribute());
    });

app.Run();

// Serve ai test di integrazione (WebApplicationFactory<Program>).
public partial class Program;
