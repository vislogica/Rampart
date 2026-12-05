namespace Rampart.Web.Chapters.Ch05.Secure;

// SECURE VERSION (process). Chapter 5 is not an attack to run, but a habit:
// check the packages you use and keep them up to date. The commands and settings are collected here.
public static class DependencyHygiene
{
    #region book: dependency-check
    // Lists packages with known vulnerabilities, direct and pulled in by others (transitive).
    // To run on every build and in the continuous integration (CI) pipeline:
    public const string CheckVulnerable = "dotnet list package --vulnerable --include-transitive";

    // Lists packages for which a newer version exists:
    public const string CheckOutdated = "dotnet list package --outdated";

    // In the project file (.csproj), to pin versions and notice every change:
    //   <RestorePackagesWithLockFile>true</RestorePackagesWithLockFile>
    // and, in CI, restore in "locked mode", which fails if the lock file does not match:
    //   dotnet restore --locked-mode
    public const string LockFileSetting = "<RestorePackagesWithLockFile>true</RestorePackagesWithLockFile>";
    #endregion
}
