using System.Net.Http.Json;
using Dapper;
using Rampart.Web.Data;

namespace Rampart.Web.Lab;

// Common base of the cases: the tools that almost every attack needs.
public abstract class LabCaseBase : ILabCase
{
    public abstract int Chapter { get; }
    public abstract string Slug { get; }
    public abstract string Title { get; }
    public abstract string Summary { get; }
    public abstract string BookReference { get; }
    public abstract string Owasp { get; }
    public abstract string Iso27001 { get; }
    public abstract CodeLocation VulnerableCode { get; }
    public abstract CodeLocation SecureCode { get; }
    public abstract string TestClass { get; }

    public virtual bool VulnerableAvailable => true;

    public virtual bool IsProcess => false;

    public virtual string? ProcessCommand => null;

    public virtual IReadOnlyList<string> ProcessSteps => [];

    public virtual string? ManualPage => null;

    public virtual string? ManualHint => null;

    public virtual ManualTrial? Trial => null;

    public virtual IReadOnlyList<string> LabUsers => [];

    public abstract Task RunAsync(CodeVariant variant, AttackRun run, LabContext context, CancellationToken ct);

    // Base address of the chosen version: /lab/chNN/vulnerable or /lab/chNN/secure.
    protected string Api(CodeVariant variant) => LabContext.BasePath(Chapter, variant);

    // Reads a value straight from the database, to check what really happened.
    protected static async Task<T> ReadAsync<T>(LabContext context, string sql, object? args = null)
    {
        await using var db = await context.Services.GetRequiredService<DbConnectionFactory>().OpenAsync();
        return await db.QuerySingleAsync<T>(sql, args);
    }

    // Writes the server response to the log, with the error message if there is one.
    protected static async Task LogResponseAsync(AttackRun run, HttpResponseMessage response, CancellationToken ct)
    {
        var line = $"Server response: {(int)response.StatusCode} {response.ReasonPhrase}";
        if (!response.IsSuccessStatusCode && response.Content.Headers.ContentType?.MediaType == "application/problem+json")
        {
            var problem = await response.Content.ReadFromJsonAsync<ProblemBody>(ct);
            if (!string.IsNullOrEmpty(problem?.Detail)) line += $", \"{problem.Detail}\"";
        }
        run.Log(line + ".");
    }

    private sealed record ProblemBody(string? Detail);
}
