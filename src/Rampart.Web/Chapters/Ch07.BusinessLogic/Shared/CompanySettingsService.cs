using System.Data.Common;
using Dapper;
using Rampart.Web.Data;

namespace Rampart.Web.Chapters.Ch07;

// Changing the company bank account: a legitimate operation, reserved for administrators.
// In case 7.2 it is used by whoever stole an administrator account.
public sealed class CompanySettingsService(DbConnectionFactory db, ILogger<CompanySettingsService> logger)
{
    public async Task ChangePaymentAccountAsync(string bankAccount, string changedBy)
    {
        // STEP 1: open the connection and write the new bank account.
        await using DbConnection connection = await db.OpenAsync();
        string sql = "UPDATE CompanySettings SET PaymentAccount = @bankAccount WHERE Id = 1;";
        object parameters = new { bankAccount };
        await connection.ExecuteAsync(sql, parameters);

        // STEP 2: a change of bank details must always be logged (chapter 14).
        logger.LogWarning("Company bank account changed by {User}.", changedBy);
    }
}
