using Rampart.Web.Auth;
using Rampart.Web.Domain;

namespace Rampart.Web.Chapters.Ch03.Secure;

// SECURE VERSION.
// Checks the username and password posted by the sign-in page /login.
public sealed class LoginChecker(UserStore users, LoginThrottle throttle)
{
    #region book: brute-force-secure
    // Case 3.1. After a few failed attempts, the username is locked for a while: trying
    // passwords one after another becomes impractical. A successful sign-in resets the counter.
    public async Task<LoginResult> CheckAsync(string username, string password)
    {
        // STEP 1: if this name has already failed too many times, refuse at once,
        // without even looking at the password.
        bool isBlocked = throttle.IsBlocked(username);
        if (isBlocked)
        {
            return LoginResult.Blocked;
        }

        // STEP 2: look up the user by name.
        AppUser? user = await users.FindByUsernameAsync(username);

        // STEP 3: compare the password (if the user does not exist, the sign-in is wrong anyway).
        bool passwordIsCorrect = AuthEndpoints.VerifyPassword(user, password);

        // STEP 4: wrong password: the attempt is counted. After 5 failures the name stays
        // locked for 15 minutes.
        if (!passwordIsCorrect)
        {
            throttle.RecordFailure(username);
            return LoginResult.WrongPassword;
        }

        // STEP 5: right password: the failure counter is reset.
        throttle.Reset(username);
        LoginResult result = LoginResult.Success(user!);
        return result;
    }
    #endregion
}
