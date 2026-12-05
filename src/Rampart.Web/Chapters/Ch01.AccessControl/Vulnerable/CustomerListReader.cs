using System.Security.Claims;
using Rampart.Web.Data;

namespace Rampart.Web.Chapters.Ch01.Vulnerable;

// VULNERABLE VERSION. Deliberately insecure code, for the Lab only.
// Reads the list shown by the staff page /customers.
public sealed class CustomerListReader(DbConnectionFactory factory)
{
    #region book: function-level-vulnerable
    // Case 1.2. The customer list with bank account and credit limit is reserved for staff. The menu does not
    // show the "Customers" item to portal customers, but here the role is not checked: anyone who types
    // /customers in the address bar gets in.
    public async Task<CustomerListResult> ReadAsync(ClaimsPrincipal user)
    {
        // STEP 1: read the full customer list.
        // No check on who is asking: user is never used.
        IReadOnlyList<CustomerRow> customers = await Ch01Shared.AllCustomersAsync(factory);

        // STEP 2: si restituisce l'elenco, a chiunque sia collegato.
        CustomerListResult result = new CustomerListResult(AccessDenied: false, Customers: customers);
        return result;
    }
    #endregion
}
