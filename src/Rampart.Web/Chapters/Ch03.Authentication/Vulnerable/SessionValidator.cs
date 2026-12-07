using System.Security.Claims;

namespace Rampart.Web.Chapters.Ch03.Vulnerable;

// VULNERABLE VERSION. Deliberately insecure code, for the Lab only.
// Decides, on every request, whether the session cookie is still valid (see Auth/SessionCheck.cs).
public sealed class SessionValidator
{
    #region book: session-vulnerable
    // Case 3.2. The session cookie is trusted: as long as it is valid, the user is inside, even if
    // in the meantime it has been deactivated or its password has been changed.
    public Task<bool> IsStillValidAsync(ClaimsPrincipal user)
    {
        // STEP 1: the cookie is signed by the server and has not expired: for this code that is enough.
        // Nobody asks the database whether the user still exists or has been deactivated.
        bool isValid = true;

        // STEP 2: let the request through, as if the user were still valid.
        return Task.FromResult(isValid);
    }
    #endregion
}
