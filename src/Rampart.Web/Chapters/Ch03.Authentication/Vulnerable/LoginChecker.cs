using Rampart.Web.Auth;
using Rampart.Web.Domain;

namespace Rampart.Web.Chapters.Ch03.Vulnerable;

// VULNERABLE VERSION. Deliberately insecure code, for the Lab only.
// Checks the username and password posted by the sign-in page /login.
public sealed class LoginChecker(UserStore users)
{
    #region book: brute-force-vulnerable
    // Case 3.1. No limit on attempts: you can try as many passwords as you like, as
    // fast as you like. Sooner or later the right one is found.
    public async Task<LoginResult> CheckAsync(string username, string password)
    {
        // STEP 1: look up the user by name.
        AppUser? user = await users.FindByUsernameAsync(username);

        // STEP 2: compare the password (if the user does not exist, the sign-in is wrong anyway).
        // Nobody counts the failed attempts: an attacker can repeat this step thousands of
        // times, until the right password turns up.
        bool passwordIsCorrect = AuthEndpoints.VerifyPassword(user, password);

        // STEP 3: wrong password: refuse, and that is all.
        if (!passwordIsCorrect)
        {
            return LoginResult.WrongPassword;
        }

        // STEP 4: right password: sign-in succeeded.
        LoginResult result = LoginResult.Success(user!);
        return result;
    }
    #endregion
}
