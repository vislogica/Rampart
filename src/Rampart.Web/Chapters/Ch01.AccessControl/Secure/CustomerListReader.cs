using System.Security.Claims;
using Rampart.Web.Data;

namespace Rampart.Web.Chapters.Ch01.Secure;

// SECURE VERSION.
// Reads the list shown by the staff page /customers.
public sealed class CustomerListReader(DbConnectionFactory factory)
{
    #region book: function-level-secure
    // Case 1.2. The role is checked here, on the server, on every request: it does not matter what
    // the menu shows or hides.
    public async Task<CustomerListResult> ReadAsync(ClaimsPrincipal user)
    {
        // STEP 1: check the role of the signed-in user.
        bool isAdmin = user.IsInRole("Admin");
        bool isOperator = user.IsInRole("Operator");
        bool isStaff = isAdmin || isOperator;

        // STEP 2: anyone who is not staff gets "access denied", even if they typed the address by hand.
        if (!isStaff)
        {
            CustomerListResult denied = new CustomerListResult(AccessDenied: true, Customers: []);
            return denied;
        }

        // STEP 3: read the customer list.
        IReadOnlyList<CustomerRow> customers = await Ch01Shared.AllCustomersAsync(factory);

        // STEP 4: si restituisce l'elenco.
        CustomerListResult result = new CustomerListResult(AccessDenied: false, Customers: customers);
        return result;
    }
    #endregion
}
