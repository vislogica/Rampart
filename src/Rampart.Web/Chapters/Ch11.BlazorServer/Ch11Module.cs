using Rampart.Web.Chapters.Ch11.Scenarios;
using Rampart.Web.Chapters.Ch11.Secure;
using Rampart.Web.Chapters.Ch11.Vulnerable;
using Rampart.Web.Lab;

namespace Rampart.Web.Chapters.Ch11;

// Chapter 11 — Blazor Server specifics.
// There are no APIs here: the cases are about Blazor pages and services. The trials are done on two
// real pages of the customer portal, which choose the version from the trial cookie (outside a trial, the
// secure one):
//   /portal/invoices     "My invoices"         (case 11.1, shared singleton service)
//   /portal/quantities   "My draft orders"     (case 11.2, [JSInvokable] method from the console)
public sealed class Ch11Module : ILabChapterModule
{
    public int Chapter => 11;

    public void AddServices(IServiceCollection services)
    {
        services.AddVulnerableMyInvoices();
        services.AddSecureMyInvoices();

        services.AddSingleton<ILabCase, SharedSingletonCase>();
        services.AddSingleton<ILabCase, JsInvokableCase>();
    }

    public void MapEndpoints(IEndpointRouteBuilder app) { }
}
