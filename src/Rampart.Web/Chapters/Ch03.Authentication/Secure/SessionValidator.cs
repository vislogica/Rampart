using System.Security.Claims;
using Rampart.Web.Auth;
using Rampart.Web.Domain;

namespace Rampart.Web.Chapters.Ch03.Secure;

// SECURE VERSION.
// Decides, on every request, whether the session cookie is still valid (see Auth/SessionCheck.cs).
public sealed class SessionValidator(UserStore users)
{
    #region book: session-secure
    // Case 3.2. On every request we check again that the user exists and is still active: if it
    // has been deactivated, the old cookie is no longer valid.
    public async Task<bool> IsStillValidAsync(ClaimsPrincipal user)
    {
        // STEP 1: from the session cookie we take only the user's number.
        int? userId = user.GetUserId();
        if (userId is null)
        {
            return false;
        }

        // STEP 2: read the user again from the database, on every request.
        AppUser? currentUser = await users.FindByIdAsync(userId.Value);

        // STEP 3: user deleted or deactivated: the old cookie is no longer valid.
        if (currentUser is null)
        {
            return false;
        }
        if (!currentUser.IsActive)
        {
            return false;
        }

        // STEP 4: the user exists and is active: the session stays valid.
        return true;
    }
    #endregion
}
