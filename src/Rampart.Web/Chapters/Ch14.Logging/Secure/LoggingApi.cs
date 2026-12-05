namespace Rampart.Web.Chapters.Ch14.Secure;

// SECURE VERSION.
// These two methods are called by the real pages: the real sign-in (case 14.1) and deactivating
// a user from the Users page (case 14.2), during the trial.
public static class LoggingApi
{
    #region book: secrets-in-logs-secure
    // Case 14.1. The useful event is logged (who tried to sign in), but never the secret.
    // The password is not written to the log in any form.
    public static void LogLoginAttempt(ILogger logger, LoginAttemptRequest request)
    {
        // STEP 1: only the username goes to the log. The password is never written.
        logger.LogInformation("Sign-in attempt for user {Username}.", request.Username);

        // STEP 2: if the whole request has to be logged, it goes through SafeLog, which masks
        // the fields marked as sensitive (here the password).
        string requestText = SafeLog.Describe(request);
        logger.LogInformation("Request data: {Request}", requestText);
    }
    #endregion

    #region book: missing-audit-secure
    // Case 14.2. The deactivation leaves an audit entry: who did it, on whom, when.
    public static void LogDeactivation(ILogger logger, string actorName, int userId)
    {
        // An audit entry is left: who acted and on whom. The log adds the time.
        logger.LogInformation("AUDIT: user {Actor} deactivated the user with id {TargetId}.",
            actorName, userId);
    }
    #endregion
}
