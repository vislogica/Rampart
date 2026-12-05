using Microsoft.AspNetCore.DataProtection;

namespace Rampart.Web.Chapters.Ch06.Secrets;

// SECURE VERSION (case 6.2).
// The Data Protection keys sign and encrypt the session cookies and the antiforgery tokens.
// They must be stored in a stable, protected place: that way they survive restarts and, with several servers,
// they are the same for all of them.
public static class DataProtectionConfig
{
    #region book: persistent-keys
    // Without this configuration the keys live only in memory: they change on every restart, and all
    // the session cookies and antiforgery tokens already issued stop being valid. Here instead the keys
    // are saved on disk (in production: a protected volume or a cloud key manager).
    public static void Configure(IServiceCollection services, string keyFolder)
    {
        // STEP 1: turn on Data Protection, which signs and encrypts the session cookies.
        IDataProtectionBuilder builder = services.AddDataProtection();

        // STEP 2: the keys are saved in a stable folder: they survive restarts.
        DirectoryInfo folder = new DirectoryInfo(keyFolder);
        builder.PersistKeysToFileSystem(folder);

        // STEP 3: same name on every server: that way they share the same keys.
        builder.SetApplicationName("Rampart");
    }
    #endregion
}
