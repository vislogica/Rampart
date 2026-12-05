using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;
using Rampart.Web.Lab;

namespace Rampart.Web.Chapters.Ch06.Scenarios;

// Case 6.2: without a stable location for the Data Protection keys, a protected token does not
// survive an application restart. Here two instances simulate two startups (or two servers).
public sealed class DataProtectionKeysCase : Ch06Case
{
    public override string Slug => "data-protection-keys";
    public override string Title => "Ephemeral Data Protection keys";
    public override string Summary =>
        "The keys that sign the session cookies: where ASP.NET Core stores them, what happens if they change on a restart, how to pin them in a stable, shared place.";
    public override string BookReference => "chapter 6, case 6.2";
    public override CodeLocation VulnerableCode => new("Ch06.Secrets/Vulnerable/KeyRingConfig.cs", "ephemeral-keys-vulnerable");
    public override CodeLocation SecureCode => new("Ch06.Secrets/Secure/DataProtectionConfig.cs", "persistent-keys");

    // "Process" chapter: you look at where the keys live and watch the effect of a restart.
    public override bool IsProcess => true;

    public override IReadOnlyList<string> ProcessSteps =>
    [
        "Start Rampart and sign in, for example as anna.",
        "Open the folder where ASP.NET Core stores the Data Protection keys: on Windows %LOCALAPPDATA%\\ASP.NET\\DataProtection-Keys. You find some key-....xml files: they are the keys that sign your session cookie.",
        "Restart Rampart and reload the page: you stay signed in, because the keys were saved on disk and did not change.",
        "Simulate the vulnerable case: stop Rampart, rename that folder (as if the keys were gone), restart and reload. Now you have been signed out: new keys, the old cookie is no longer valid. This is what happens when there is no stable location, as is typical in containers without a dedicated volume.",
        "To pin the keys explicitly and share them across several servers, use PersistKeysToFileSystem and SetApplicationName: that is the secure version in src/Rampart.Web/Chapters/Ch06.Secrets/Secure/DataProtectionConfig.cs.",
    ];

    public override Task RunAsync(CodeVariant variant, AttackRun run, LabContext context, CancellationToken ct)
    {
        var root = Path.Combine(Path.GetTempPath(), "rampart-ch06", Guid.NewGuid().ToString("N"));
        // Secure version: the two instances use the same folder (stable, shared location).
        // Vulnerable version: different folders, like two startups/servers without shared keys.
        var folderA = Path.Combine(root, "a");
        var folderB = variant == CodeVariant.Secure ? folderA : Path.Combine(root, "b");

        const string payload = "lumen-optics-session";
        var first = Ch06Shared.BuildProtection(folderA).CreateProtector("session");
        var token = first.Protect(payload);
        run.Log("A session token is protected when the application starts.");

        run.Log(variant == CodeVariant.Secure
            ? "The application restarts, but the keys are saved in a stable, shared folder."
            : "The application restarts and generates new keys (no stable location for the old ones).");
        var second = Ch06Shared.BuildProtection(folderB).CreateProtector("session");

        try
        {
            var read = second.Unprotect(token);
            run.Log($"After the restart, the token is read back correctly: \"{read}\".");
            run.Blocked("The token survives the restart: the keys were in a stable place, users stay signed in.");
        }
        catch (CryptographicException)
        {
            run.Log("After the restart, the token can no longer be read: the keys have changed.");
            run.Succeeded("The token is no longer valid after the restart: with ephemeral keys, every restart signs " +
                          "all users out and the antiforgery tokens already issued stop working.");
        }

        try { Directory.Delete(root, recursive: true); } catch { /* best-effort cleanup */ }
        return Task.CompletedTask;
    }
}
