using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;

namespace Rampart.Web.Lab;

// Remembers in the reader's browser which trials they have already done.
// A case counts as tried when the attack has been run on both versions
// (or only on the secure one, if there is no vulnerable version, as in chapter 5).
public sealed class LabProgressStore(ProtectedLocalStorage storage)
{
    private const string Key = "rampart-lab-progress";

    public async Task<HashSet<string>> LoadAsync()
    {
        try
        {
            var result = await storage.GetAsync<string[]>(Key);
            return result.Success && result.Value is not null ? [.. result.Value] : [];
        }
        catch (Exception)
        {
            // Unreadable data (for example after the keys change): start from scratch.
            return [];
        }
    }

    public async Task MarkAsync(ILabCase labCase, CodeVariant variant)
    {
        var done = await LoadAsync();
        if (done.Add(LabRegistry.ProgressKey(labCase, variant)))
            await storage.SetAsync(Key, done.ToArray());
    }

    public static bool IsComplete(HashSet<string> done, ILabCase labCase)
    {
        // STEP 1: the secure version must always be tried.
        bool secureTried = done.Contains(LabRegistry.ProgressKey(labCase, CodeVariant.Secure));
        if (!secureTried)
        {
            return false;
        }

        // STEP 2: process chapter (no attack to launch): marking the check is enough.
        if (labCase.IsProcess)
        {
            return true;
        }

        // STEP 3: if the case has no vulnerable version, the trial on the secure version is enough.
        if (!labCase.VulnerableAvailable)
        {
            return true;
        }

        // STEP 4: otherwise the trial on the vulnerable version is needed too.
        bool vulnerableTried = done.Contains(LabRegistry.ProgressKey(labCase, CodeVariant.Vulnerable));
        return vulnerableTried;
    }
}
