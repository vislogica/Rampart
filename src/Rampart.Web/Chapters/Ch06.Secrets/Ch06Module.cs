using Rampart.Web.Lab;

namespace Rampart.Web.Chapters.Ch06;

// Chapter 6 — Secrets and Data Protection keys.
//   /lab/ch06/vulnerable/...  vulnerable version (case 6.1)
//   /lab/ch06/secure/...      secure version (case 6.1)
// Case 6.2 has no endpoint: it works directly on the Data Protection keys.
public sealed class Ch06Module : ILabChapterModule
{
    public int Chapter => 6;

    public void AddServices(IServiceCollection services)
    {
        services.AddSingleton<ILabCase, Scenarios.SecretInCodeCase>();
        services.AddSingleton<ILabCase, Scenarios.DataProtectionKeysCase>();
    }

    public void MapEndpoints(IEndpointRouteBuilder app)
    {
        var vulnerable = app.MapGroup(LabContext.BasePath(Chapter, CodeVariant.Vulnerable)).RequireAuthorization();
        Vulnerable.SecretApi.Map(vulnerable);

        var secure = app.MapGroup(LabContext.BasePath(Chapter, CodeVariant.Secure)).RequireAuthorization();
        Secure.SecretApi.Map(secure);
    }
}
