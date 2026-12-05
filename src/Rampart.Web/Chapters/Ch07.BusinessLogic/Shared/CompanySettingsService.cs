using System.Data.Common;
using Dapper;
using Rampart.Web.Data;

namespace Rampart.Web.Chapters.Ch07;

// Cambio dell'IBAN aziendale: è un'operazione legittima, riservata agli amministratori.
// Nel caso 7.2 la usa chi ha rubato un account amministratore.
public sealed class CompanySettingsService(DbConnectionFactory db, ILogger<CompanySettingsService> logger)
{
    public async Task ChangePaymentAccountAsync(string bankAccount, string changedBy)
    {
        // STEP 1: si apre la connessione e si scrive il nuovo IBAN.
        await using DbConnection connection = await db.OpenAsync();
        string sql = "UPDATE CompanySettings SET PaymentAccount = @bankAccount WHERE Id = 1;";
        object parameters = new { bankAccount };
        await connection.ExecuteAsync(sql, parameters);

        // STEP 2: un cambio di coordinate bancarie va sempre registrato (capitolo 14).
        logger.LogWarning("IBAN aziendale cambiato da {User}.", changedBy);
    }
}
