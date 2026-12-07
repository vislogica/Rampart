namespace Rampart.Web.Chapters.Ch14.Vulnerable;

// VULNERABLE VERSION. Deliberately insecure code, for the Lab only.
// These two methods are called by the real pages: the real sign-in (case 14.1) and deactivating
// a user from the Users page (case 14.2), during the trial.
public static class LoggingApi
{
    #region book: secrets-in-logs-vulnerable
    // Case 14.1. To "investigate sign-ins better," the entire contents of the sign-in
    // request is logged, password included: the secret ends up in clear text in the log.
    // Anyone who reads the logs (colleagues, vendors, an outside service) sees it in clear text.
    public static void LogLoginAttempt(ILogger logger, string username, string password)
    {
        logger.LogInformation("Sign-in attempt: user={Username}, password={Password}",
            username, password);
    }
    #endregion

    #region book: missing-audit-vulnerable
    // Case 14.2. Deactivating a user leaves no trace at all: afterward it is impossible
    // to know who deactivated whom, and when. Nothing is written to the log here.
    public static void LogDeactivation(ILogger logger, string actorName, int userId)
    {
        // No audit entry: the sensitive operation is not logged.
    }
    #endregion
}
