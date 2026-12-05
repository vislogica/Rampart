using System.Security.Claims;
using Rampart.Web.Auth;
using Rampart.Web.Data;
using Rampart.Web.Domain;

namespace Rampart.Web.Chapters.Ch11.Vulnerable;

// VULNERABLE VERSION. Deliberately insecure code, for the Lab only.
// Customer portal: the "My invoices" page asks a service for the invoices, and the service remembers
// the signed-in customer so it does not have to receive it every time.

#region book: invoices-vulnerable
// The signed-in customer, remembered by the service. The page sets it when it opens.
public sealed class PortalUserContext
{
    public int? CustomerId { get; private set; }
    public string CustomerName { get; private set; } = "";

    public void SetUser(ClaimsPrincipal user)
    {
        // The customer of whoever opened the page is remembered. But the instance is one for everyone:
        // the next user who opens the page overwrites these values.
        CustomerId = user.GetCustomerId();
        CustomerName = user.GetDisplayName();
    }
}

public sealed class MyInvoicesService(PortalUserContext current, RampartQueries queries)
{
    public async Task<IReadOnlyList<Invoice>> GetAsync()
    {
        // STEP 1: the customer is read from the shared context: it is the last customer who opened
        // the page, not necessarily who is asking for the invoices now.
        int? customerId = current.CustomerId;
        if (customerId is null)
        {
            return new List<Invoice>();
        }

        // STEP 2: read that customer's invoices.
        IReadOnlyList<Invoice> invoices = await queries.GetInvoicesForCustomerAsync(customerId.Value);
        return invoices;
    }
}

public static class MyInvoicesRegistration
{
    // Singleton: a single instance for the whole application, shared by every user.
    public static IServiceCollection AddVulnerableMyInvoices(this IServiceCollection services)
    {
        services.AddSingleton<PortalUserContext>();
        services.AddSingleton<MyInvoicesService>();
        return services;
    }
}
#endregion
