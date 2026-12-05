using System.Collections.Concurrent;

namespace Rampart.Web.Chapters.Ch03;

#region book: attempt-counter
// Counts failed sign-in attempts per user and locks temporarily after too many failures.
// Only the secure version of case 3.1 uses it.
public sealed class LoginThrottle(TimeProvider clock)
{
    public const int MaxFailures = 5;
    public static readonly TimeSpan Window = TimeSpan.FromMinutes(15);

    // For each username: how many failures it has and until when it stays locked.
    private sealed record Failures(int Count, DateTimeOffset BlockedUntil);

    // The actual counter: an in-memory list, one row per username
    // (e.g. "lumen" -> 3 failures). "Lumen" and "lumen" count as the same name.
    private readonly ConcurrentDictionary<string, Failures> _failuresByUser =
        new(StringComparer.OrdinalIgnoreCase);

    public bool IsBlocked(string username)
    {
        // STEP 1: if the name has no recorded failures, it is not locked.
        bool hasFailures = _failuresByUser.TryGetValue(username, out Failures? failures);
        if (!hasFailures || failures is null)
        {
            return false;
        }

        // STEP 2: it is locked if it has reached the maximum number of failures
        // and the lock has not expired yet.
        bool tooManyFailures = failures.Count >= MaxFailures;
        DateTimeOffset now = clock.GetUtcNow();
        bool blockStillActive = now < failures.BlockedUntil;
        bool blocked = tooManyFailures && blockStillActive;
        return blocked;
    }

    public void RecordFailure(string username)
    {
        // STEP 1: the lock, when it kicks in, lasts 15 minutes from the last failure.
        DateTimeOffset now = clock.GetUtcNow();
        DateTimeOffset blockedUntil = now + Window;

        // STEP 2: add a failure to the name's count (the first failure creates the count).
        Failures firstFailure = new(1, blockedUntil);
        _failuresByUser.AddOrUpdate(username, firstFailure,
            (_, previous) => new Failures(previous.Count + 1, blockedUntil));
    }

    public void Reset(string username)
    {
        // Successful sign-in: the name's failures are cleared.
        _failuresByUser.TryRemove(username, out _);
    }
}
#endregion
