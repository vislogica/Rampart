using System.Data.Common;
using Dapper;
using Rampart.Web.Infrastructure;
using Rampart.Web.Lab;

namespace Rampart.Web.Data;

// Creates the database on first start and puts it back to the initial state with "Reset data".
public sealed class DatabaseInitializer(
    DbConnectionFactory factory,
    IEnumerable<ILabChapterModule> chapters,
    InMemoryLogStore logStore,
    ILogger<DatabaseInitializer> logger)
{
    private static readonly SemaphoreSlim Gate = new(1, 1);

    public async Task EnsureCreatedAsync(CancellationToken ct = default)
    {
        await Gate.WaitAsync(ct);
        try
        {
            await using var db = await factory.OpenAsync(ct);
            var exists = await db.ExecuteScalarAsync<long>(
                "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = 'Customer';");
            if (exists == 0)
                await CreateAndSeedAsync(db, ct);
        }
        finally { Gate.Release(); }
    }

    public async Task ResetAsync(CancellationToken ct = default)
    {
        await Gate.WaitAsync(ct);
        try
        {
            await using var db = await factory.OpenAsync(ct);
            await db.ExecuteAsync("PRAGMA foreign_keys = OFF;");
            var tables = await db.QueryAsync<string>(
                "SELECT name FROM sqlite_master WHERE type = 'table' AND name NOT LIKE 'sqlite_%';");
            foreach (var table in tables)
                await db.ExecuteAsync($"DROP TABLE \"{table}\";"); // names read from the catalog, not from the user
            await db.ExecuteAsync("PRAGMA foreign_keys = ON;");
            await CreateAndSeedAsync(db, ct);
            logStore.Clear();
            logger.LogInformation("Data reset to the initial state.");
        }
        finally { Gate.Release(); }
    }

    private async Task CreateAndSeedAsync(DbConnection db, CancellationToken ct)
    {
        await db.ExecuteAsync("PRAGMA journal_mode = WAL;");
        await using var tx = await db.BeginTransactionAsync(ct);
        await db.ExecuteAsync(ReadSchema(), transaction: tx);
        await SeedData.InsertAsync(db, tx);
        // Each chapter can add its own tables and data.
        foreach (var chapter in chapters)
            await chapter.InitializeDatabaseAsync(db, tx, ct);
        await tx.CommitAsync(ct);
    }

    private static string ReadSchema()
    {
        using var stream = typeof(DatabaseInitializer).Assembly.GetManifestResourceStream("Rampart.Schema.sql")
            ?? throw new InvalidOperationException("Database schema not found.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
