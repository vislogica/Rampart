using System.Reflection;
using Rampart.Web.Auth;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;

namespace Rampart.Web.Lab;

public static class LabSetup
{
    // Finds the chapter modules (the classes that implement ILabChapterModule) and registers them.
    public static IServiceCollection AddRampartLab(this IServiceCollection services)
    {
        var modules = typeof(LabSetup).Assembly.GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false } && typeof(ILabChapterModule).IsAssignableFrom(t))
            .Select(t => (ILabChapterModule)Activator.CreateInstance(t)!)
            .OrderBy(m => m.Chapter)
            .ToList();

        foreach (var module in modules)
        {
            services.AddSingleton(module);
            module.AddServices(services);
        }

        services.AddSingleton<MatcherPolicy, TrialVariantMatcherPolicy>();
        services.AddSingleton<ILabStateReset, DatabaseReset>();
        services.AddSingleton<LabRegistry>();
        services.AddSingleton<ILabClientFactory, LabClientFactory>();
        services.AddScoped<LabCaseRunner>();
        services.AddScoped<LabProgressStore>();
        return services;
    }

    public static void MapRampartLab(this WebApplication app)
    {
        foreach (var module in app.Services.GetServices<ILabChapterModule>())
            module.MapEndpoints(app);

        // "Start the trial": sign out of the application, remember case and version in the trial
        // cookie and go to the sign-in page, like a user arriving from outside.
        // It is a form with an antiforgery token: another site cannot start a trial (nor sign you out).
        app.MapPost("/lab/trial/start", async ([FromForm] StartTrialForm form, HttpContext http, LabRegistry registry,
            IEnumerable<ILabStateReset> resets) =>
        {
            var labCase = registry.Find(form.Chapter, form.CaseSlug ?? "");
            if (labCase?.Trial is null) return Results.BadRequest();
            if (!Enum.TryParse<CodeVariant>(form.Variant, out var variant)) return Results.BadRequest();

            foreach (var reset in resets) await reset.ResetAsync();
            await http.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            var trial = new ActiveTrial(labCase.Chapter, labCase.Slug, variant);
            http.Response.Cookies.Append(ActiveTrial.CookieName, trial.ToCookieValue(), new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.Lax,
                IsEssential = true,
            });
            return Results.LocalRedirect($"/login?returnUrl={Uri.EscapeDataString(labCase.Trial.StartPath)}");
        }).AllowAnonymous();

        // End of the trial: delete the cookie, sign out and go back to the chapter page.
        // With Done=true the chapter page marks the trial as done.
        app.MapPost("/lab/trial/end", async ([FromForm] EndTrialForm form, HttpContext http,
            IEnumerable<ILabStateReset> resets) =>
        {
            var trial = ActiveTrial.Parse(http.Request.Cookies[ActiveTrial.CookieName]);
            foreach (var reset in resets) await reset.ResetAsync();
            http.Response.Cookies.Delete(ActiveTrial.CookieName);
            await http.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            if (trial is null) return Results.LocalRedirect("/lab");

            var chapterPath = $"/lab/{ChapterCatalog.Slug(trial.Chapter)}";
            if (form.Done)
                chapterPath += $"?tried={Uri.EscapeDataString(trial.CaseSlug)}&version={trial.Variant}";
            return Results.LocalRedirect(chapterPath);
        }).AllowAnonymous();

        // "Sign in as…": switches user without a password. It exists only because Rampart is a demo
        // app, and it is active only if Lab:AllowUserSwitch is true (see appsettings.Development.json).
        if (app.Configuration.GetValue<bool>("Lab:AllowUserSwitch"))
        {
            app.MapPost("/lab/switch-user", async ([FromForm] SwitchUserForm form, HttpContext http, UserStore users) =>
            {
                var user = await users.FindByIdAsync(form.UserId);
                if (user is not { IsActive: true }) return Results.BadRequest();
                await http.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
                    RampartClaims.CreatePrincipal(user, CookieAuthenticationDefaults.AuthenticationScheme));
                return Results.LocalRedirect(AuthEndpoints.SafeReturnUrl(form.ReturnUrl));
            });
        }
    }

    public sealed class StartTrialForm
    {
        public int Chapter { get; set; }
        public string? CaseSlug { get; set; }
        public string? Variant { get; set; }
    }

    public sealed class EndTrialForm
    {
        public bool Done { get; set; }
    }

    public sealed class SwitchUserForm
    {
        public int UserId { get; set; }
        public string? ReturnUrl { get; set; }
    }

    // On every trial the database goes back to its initial state, as with "Reset data": a trial
    // must not find the data changed by the previous one (a changed bank account, a customer turned
    // administrator, an order line at one cent).
    private sealed class DatabaseReset(Data.DatabaseInitializer database) : ILabStateReset
    {
        public Task ResetAsync() => database.ResetAsync();
    }
}
