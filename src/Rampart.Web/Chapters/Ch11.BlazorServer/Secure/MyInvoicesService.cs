using System.Security.Claims;
using Rampart.Web.Auth;
using Rampart.Web.Data;
using Rampart.Web.Domain;
using Microsoft.AspNetCore.Components.Authorization;

namespace Rampart.Web.Chapters.Ch11.Secure;

// SECURE VERSION.

#region book: invoices-secure
// No user data kept in the service: the customer is requested every time from the
// AuthenticationStateProvider, which in Blazor Server belongs to the user's circuit.
public sealed class MyInvoicesService(AuthenticationStateProvider authentication, RampartQueries queries)
{
    public async Task<IReadOnlyList<Invoice>> GetAsync()
    {
        // STEP 1: ask who the user of THIS circuit is, that is, of this browser tab.
        AuthenticationState state = await authentication.GetAuthenticationStateAsync();
        ClaimsPrincipal user = state.User;

        // STEP 2: derive the customer from the user.
        int? customerId = user.GetCustomerId();
        if (customerId is null)
        {
            return new List<Invoice>();
        }

        // STEP 3: read that customer's invoices.
        IReadOnlyList<Invoice> invoices = await queries.GetInvoicesForCustomerAsync(customerId.Value);
        return invoices;
    }
}

public static class MyInvoicesRegistration
{
    // Scoped: in Blazor Server one instance per circuit, that is, per browser tab.
    public static IServiceCollection AddSecureMyInvoices(this IServiceCollection services)
    {
        services.AddScoped<MyInvoicesService>();
        return services;
    }
}
#endregion
