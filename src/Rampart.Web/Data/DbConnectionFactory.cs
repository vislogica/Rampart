using System.Data.Common;
using Microsoft.Data.Sqlite;

namespace Rampart.Web.Data;

// Crea le connessioni al database SQLite. Tutto il codice passa da qui.
public sealed class DbConnectionFactory
{
    public DbConnectionFactory(IConfiguration configuration, IWebHostEnvironment environment)
    {
        var raw = configuration.GetConnectionString("Rampart")
            ?? throw new InvalidOperationException("Manca la stringa di connessione 'Rampart'.");
        var builder = new SqliteConnectionStringBuilder(raw);
        // Un percorso relativo si intende rispetto alla cartella del progetto.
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
