using Microsoft.AspNetCore.DataProtection;

namespace Rampart.Web.Chapters.Ch06.Vulnerable;

// VULNERABLE VERSION. Deliberately insecure code, for the Lab only.
public static class KeyRingConfig
{
    #region book: ephemeral-keys-vulnerable
    // There is no stable place to save the Data Protection keys. Without
    // PersistKeysToFileSystem (or a shared store), every application startup (and every
    // server, if there is more than one) generates its own keys. Cookies and tokens signed with the old
    // keys stop being valid, and users are signed out.
    public static void Configure(IServiceCollection services)
    {
        // STEP 1: turn on Data Protection, which signs and encrypts the session cookies.
        IDataProtectionBuilder builder = services.AddDataProtection();

        // STEP 2: the application is given a name. But it is not told where to save the keys:
        // they stay only in memory and on the next restart new ones are generated.
        builder.SetApplicationName("Rampart");
    }
    #endregion
}
