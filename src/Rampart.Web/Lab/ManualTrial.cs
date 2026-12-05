namespace Rampart.Web.Lab;

// The hands-on trial of a case: the reader signs in to the application with the named user and
// runs the attack alone, as a real user would (address bar, forms, buttons).
//   Username   who to sign in as (the password is the same for every demo user)
//   StartPath  the page where the trial starts, right after sign-in
public sealed record ManualTrial(
    string Username,
    string StartPath,
    TrialInstructions Vulnerable,
    TrialInstructions Secure);

// The instructions for one of the two versions.
//   Steps       the steps to take, in order; text between `backticks` is shown as code
//   Expected    what should happen
//   Proves      what the result proves
//   Breakpoint  where to stop with the debugger to follow the request line by line
public sealed record TrialInstructions(
    IReadOnlyList<string> Steps,
    string Expected,
    string Proves,
    BreakpointHint Breakpoint);

//   File   the file, starting from the project folder (src/Rampart.Web/...)
//   Line   the line to set the breakpoint on, described in words
//   Watch  the variables to look at in the Locals window, with what to expect
public sealed record BreakpointHint(string File, string Line, IReadOnlyList<string> Watch);

// The trial in progress: which case and which version of the code.
// It lives in the "Rampart.Trial" cookie, written when the reader presses "Start the trial" on the
// chapter page and deleted when they finish it. It only chooses which version of the code answers:
// it grants no permission, so it needs no protection.
public sealed record ActiveTrial(int Chapter, string CaseSlug, CodeVariant Variant)
{
    public const string CookieName = "Rampart.Trial";

    public string ToCookieValue() => $"{Chapter}|{CaseSlug}|{Variant}";

    public static ActiveTrial? Parse(string? cookieValue)
    {
        if (string.IsNullOrEmpty(cookieValue)) return null;
        var parts = cookieValue.Split('|');
        if (parts.Length != 3) return null;
        if (!int.TryParse(parts[0], out var chapter)) return null;
        if (!Enum.TryParse<CodeVariant>(parts[2], out var variant)) return null;
        return new ActiveTrial(chapter, parts[1], variant);
    }
}

// Passed to every page (cascading value): the application pages use it to know
// which version of the code to call.
public sealed class LabTrialState(ActiveTrial? current)
{
    public ActiveTrial? Current { get; } = current;

    // The version of the code to use for a case. Outside a trial, and in cases other than
    // the one being tried, the application always uses the secure version.
    public CodeVariant VariantFor(int chapter, string caseSlug)
    {
        if (Current is null) return CodeVariant.Secure;
        if (Current.Chapter != chapter) return CodeVariant.Secure;
        if (!string.Equals(Current.CaseSlug, caseSlug, StringComparison.OrdinalIgnoreCase)) return CodeVariant.Secure;
        return Current.Variant;
    }
}
