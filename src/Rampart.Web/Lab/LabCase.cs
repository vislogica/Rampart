namespace Rampart.Web.Lab;

// The two versions of the code of each case.
public enum CodeVariant { Vulnerable, Secure }

public enum AttackOutcome { NotRun, Succeeded, Blocked, Error }

// A source file and the "#region book: ..." region to show on screen and in the book.
public sealed record CodeLocation(string File, string Region);

// A Lab case: a demo attack you try on the two versions.
public interface ILabCase
{
    int Chapter { get; }
    string Slug { get; }               // parte dell'indirizzo: /lab/ch07/{Slug}
    string Title { get; }
    string Summary { get; }            // two lines: what the case proves
    string BookReference { get; }      // for example "chapter 7, case 7.1"
    string Owasp { get; }
    string Iso27001 { get; }
    CodeLocation VulnerableCode { get; }
    CodeLocation SecureCode { get; }
    string TestClass { get; }          // where the case's automated tests live

    // false when the vulnerable version and the attack are not yet included in the project:
    // the "Vulnerable" switch stays disabled and only the secure version can be seen.
    bool VulnerableAvailable => true;

    // true for "process" chapters (5, supply chain): there is no attack to launch
    // in the application, the vulnerability lives in a package and a command reveals it. The
    // chapter page shows a self-contained information card, not the "Try" button.
    bool IsProcess => false;

    // For process chapters, the command to run in the terminal (shown on the card).
    string? ProcessCommand => null;

    // For process chapters, the trial steps shown on the card (as in the book).
    IReadOnlyList<string> ProcessSteps => [];

    // The name of a demo page to try by hand, if the case has one (for example
    // "my-invoices"). The case page shows the button to open it, in the chosen version:
    // /lab/chNN/vulnerable/{ManualPage} or /lab/chNN/secure/{ManualPage}.
    string? ManualPage => null;

    // The instructions of the hands-on trial, shown above the button that opens ManualPage.
    string? ManualHint => null;

    // The hands-on trial: the reader signs in to the application and runs the attack alone. When present,
    // the chapter page shows the steps for both versions and the "Start the trial" button.
    ManualTrial? Trial => null;

    // The users (usernames) the automated trial signs in as on its own, regardless of the user
    // chosen in the menu at the top. Empty: the trial does not sign in as any user.
    IReadOnlyList<string> LabUsers => [];

    // Runs the attack against the chosen version and writes every step to run.
    Task RunAsync(CodeVariant variant, AttackRun run, LabContext context, CancellationToken ct);
}

// The log of an attack: the steps with their time and the final outcome.
public sealed class AttackRun
{
    private readonly List<AttackStep> _steps = [];
    private readonly TimeProvider _clock;

    public AttackRun(TimeProvider clock) => _clock = clock;

    public IReadOnlyList<AttackStep> Steps => _steps;
    public AttackOutcome Outcome { get; private set; } = AttackOutcome.NotRun;
    public string Verdict { get; private set; } = "";

    public void Log(string text) => _steps.Add(new AttackStep(_clock.GetLocalNow().DateTime, text));

    // A step with a long text to show as is (for example the server response),
    // in a fixed-width box that keeps the line breaks.
    public void Log(string text, string detail) => _steps.Add(new AttackStep(_clock.GetLocalNow().DateTime, text, detail));

    public void Succeeded(string why) { Outcome = AttackOutcome.Succeeded; Verdict = why; }

    public void Blocked(string why) { Outcome = AttackOutcome.Blocked; Verdict = why; }

    public void Failed(string why) { Outcome = AttackOutcome.Error; Verdict = why; }
}

public sealed record AttackStep(DateTime At, string Text, string? Detail = null);

// What an attack needs: the app services and an HTTP client pointing at the app itself.
public sealed class LabContext(IServiceProvider services, ILabClientFactory clients)
{
    public IServiceProvider Services { get; } = services;
    public ILabClientFactory Clients { get; } = clients;

    // Every trial starts from the initial data, so the result does not depend on earlier trials.
    public async Task ResetDataAsync(AttackRun run, CancellationToken ct)
    {
        await Services.GetRequiredService<Data.DatabaseInitializer>().ResetAsync(ct);
        run.Log("Data reset to its initial state.");
    }

    // The two versions of each chapter have different addresses: /lab/ch07/vulnerable/... and /lab/ch07/secure/...
    public static string BasePath(int chapter, CodeVariant variant) =>
        $"/lab/{ChapterCatalog.Slug(chapter)}/{(variant == CodeVariant.Vulnerable ? "vulnerable" : "secure")}";
}
