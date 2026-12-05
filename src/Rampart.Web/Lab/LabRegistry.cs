namespace Rampart.Web.Lab;

// The list of cases registered by the chapters, and the execution of an attack.
public sealed class LabRegistry(IEnumerable<ILabCase> cases)
{
    private readonly IReadOnlyList<ILabCase> _cases = cases.OrderBy(c => c.Chapter).ToList();

    public IReadOnlyList<ILabCase> All => _cases;

    public IReadOnlyList<ILabCase> ForChapter(int chapter) => _cases.Where(c => c.Chapter == chapter).ToList();

    public ILabCase? Find(int chapter, string slug) =>
        _cases.FirstOrDefault(c => c.Chapter == chapter && string.Equals(c.Slug, slug, StringComparison.OrdinalIgnoreCase));

    // Key used to remember which trials the reader has already done.
    public static string ProgressKey(ILabCase labCase, CodeVariant variant) =>
        $"{ChapterCatalog.Slug(labCase.Chapter)}/{labCase.Slug}/{variant}";
}

public sealed class LabCaseRunner(IServiceProvider services, ILabClientFactory clients, TimeProvider clock,
    ILogger<LabCaseRunner> logger)
{
    public async Task<AttackRun> RunAsync(ILabCase labCase, CodeVariant variant, CancellationToken ct = default)
    {
        var run = new AttackRun(clock);
        await using var scope = services.CreateAsyncScope();
        try
        {
            await labCase.RunAsync(variant, run, new LabContext(scope.ServiceProvider, clients), ct);
            if (run.Outcome == AttackOutcome.NotRun)
                run.Failed("The case did not report an outcome.");
        }
        catch (HttpRequestException ex)
        {
            logger.LogWarning(ex, "The Lab cannot connect to the application.");
            run.Failed("The Lab cannot connect to the application. If you use https, run once " +
                       "'dotnet dev-certs https --trust' (see README).");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error during case {Case}.", labCase.Slug);
            run.Failed("Unexpected error during the trial: the details are in the Log.");
        }
        logger.LogInformation("Lab: {Case} ({Variant}) → {Outcome}.", labCase.Slug, variant, run.Outcome);
        return run;
    }
}
