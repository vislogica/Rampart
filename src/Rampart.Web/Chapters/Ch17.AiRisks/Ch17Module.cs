using Rampart.Web.Auth;
using Rampart.Web.Lab;

namespace Rampart.Web.Chapters.Ch17;

// Chapter 17 — Risks of apps that use AI.
// The "Assistant" page of the customer portal (/portal/assistant) sends each question to one of the two
// assistant addresses, registered once per version:
//   POST /assistant/ask      free answer, with the order notes          (case 17.1, prompt injection)
//   POST /assistant/orders   a customer's orders                        (case 17.2, excessive access)
// The version chosen by the trial cookie answers; outside a trial, the secure one.
public sealed class Ch17Module : ILabChapterModule
{
    public int Chapter => 17;

    public void AddServices(IServiceCollection services)
    {
        services.AddSingleton<ILabCase, Scenarios.PromptInjectionCase>();
        services.AddSingleton<ILabCase, Scenarios.ExcessiveAccessCase>();
    }

    public void MapEndpoints(IEndpointRouteBuilder app)
    {
        Vulnerable.AssistantApi.MapAsk(app.MapTrialVariant(Chapter, "prompt-injection", CodeVariant.Vulnerable)
            .MapGroup("").RequireAuthorization(Policies.Customer));
        Secure.AssistantApi.MapAsk(app.MapTrialVariant(Chapter, "prompt-injection", CodeVariant.Secure)
            .MapGroup("").RequireAuthorization(Policies.Customer));

        Vulnerable.AssistantApi.MapOrders(app.MapTrialVariant(Chapter, "excessive-access", CodeVariant.Vulnerable)
            .MapGroup("").RequireAuthorization(Policies.Customer));
        Secure.AssistantApi.MapOrders(app.MapTrialVariant(Chapter, "excessive-access", CodeVariant.Secure)
            .MapGroup("").RequireAuthorization(Policies.Customer));
    }
}
