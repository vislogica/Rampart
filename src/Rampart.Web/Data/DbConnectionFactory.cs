using System.Data.Common;
using Microsoft.Data.Sqlite;

namespace Rampart.Web.Data;

// Creates the connections to the SQLite database. All the code goes through here.
public sealed class DbConnectionFactory
{
    public DbConnectionFactory(IConfiguration configuration, IWebHostEnvironment environment)
    {
        var raw = configuration.GetConnectionString("Rampart")
            ?? throw new InvalidOperationException("The 'Rampart' connection string is missing.");
        var builder = new SqliteConnectionStringBuilder(raw);
        // A relative path is taken relative to the project folder.
        if (!Path.IsPathRooted(builder.DataSource))
            builder.DataSource = Path.Combine(environment.ContentRootPath, builder.DataSource);
        Directory.CreateDirectory(Path.GetDirectoryName(builder.DataSource)!);
        ConnectionString = builder.ToString();
    }

    public string ConnectionString { get; }

    public async Task<DbConnection> OpenAsync(CancellationToken ct = default)
    {
        var connection = new SqliteConnection(ConnectionString);
        await connection.OpenAsync(ct);
        return connection;
    }
}
