namespace Rampart.Web.Chapters.Ch04.Vulnerable;

// VULNERABLE VERSION. Deliberately insecure code, for the Lab only.
// Decides which sites may read the portal summary (see Infrastructure/PortalEndpoints.cs).
public static class CorsHeaders
{
    #region book: cors-vulnerable
    // Case 4.2. Any site gets an answer: the request's origin is reflected and cookies are
    // allowed. Another site's JavaScript can read the signed-in customer's data.
    public static void Apply(HttpContext http)
    {
        // STEP 1: read which site the request comes from (the Origin header).
        string origin = http.Request.Headers.Origin.ToString();

        // STEP 2: whatever site it is, it gets permission to read the response, together with
        // the user's cookies. The attacker's site included.
        bool requestComesFromAWebsite = !string.IsNullOrEmpty(origin);
        if (requestComesFromAWebsite)
        {
            http.Response.Headers.AccessControlAllowOrigin = origin;
            http.Response.Headers.AccessControlAllowCredentials = "true";
        }
    }
    #endregion
}
