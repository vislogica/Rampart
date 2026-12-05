using Rampart.Web.Lab;

namespace Rampart.Web.Chapters.Ch05;

// Chapter 5 — Vulnerable components and the supply chain.
// Process chapter: a single case, with only the "secure version" (the checking habits).
public sealed class Ch05Module : ILabChapterModule
{
    public int Chapter => 5;

    public void AddServices(IServiceCollection services)
    {
        services.AddSingleton<ILabCase, Scenarios.VulnerableComponentsCase>();
    }

    public void MapEndpoints(IEndpointRouteBuilder app) { }
}
