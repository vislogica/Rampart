using Microsoft.AspNetCore.Routing.Matching;

namespace Rampart.Web.Lab;

// A real application address registered twice, once per version of the code.
// Chapters that write their endpoints directly (Map...) register the same address
// with the vulnerable version and with the secure one; on each request the one chosen
// by the trial cookie answers. Outside a trial the secure one always answers.
public sealed record TrialVariantMetadata(int Chapter, string CaseSlug, CodeVariant Variant);

public static class TrialVariantRouting
{
    // The endpoint group of one version: same address as the other, it answers only when it is its turn.
    public static RouteGroupBuilder MapTrialVariant(this IEndpointRouteBuilder app, int chapter, string caseSlug, CodeVariant variant)
    {
        var group = app.MapGroup("");
        group.WithMetadata(new TrialVariantMetadata(chapter, caseSlug, variant));
        return group;
    }
}

// While the endpoint is being chosen, it discards the version that is not being tried.
public sealed class TrialVariantMatcherPolicy : MatcherPolicy, IEndpointSelectorPolicy
{
    public override int Order => 0;

    public bool AppliesToEndpoints(IReadOnlyList<Endpoint> endpoints) =>
        endpoints.Any(e => e.Metadata.GetMetadata<TrialVariantMetadata>() is not null);

    public Task ApplyAsync(HttpContext httpContext, CandidateSet candidates)
    {
        var trial = new LabTrialState(ActiveTrial.Parse(httpContext.Request.Cookies[ActiveTrial.CookieName]));
        for (int i = 0; i < candidates.Count; i++)
        {
            var metadata = candidates[i].Endpoint.Metadata.GetMetadata<TrialVariantMetadata>();
            if (metadata is null) continue;
            if (trial.VariantFor(metadata.Chapter, metadata.CaseSlug) != metadata.Variant)
                candidates.SetValidity(i, false);
        }
        return Task.CompletedTask;
    }
}
