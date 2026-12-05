namespace Rampart.Web.Chapters.Ch04.Secure;

// SECURE VERSION.
// Called just before each response is sent (see Infrastructure/FrameProtection.cs).
public static class FrameHeaders
{
    #region book: clickjacking-secure
    // Case 4.1. No Rampart page should be shown inside another site. The two headers go on
    // every response, not only on the pages ASP.NET Core protects on its own: on endpoints
    // and files too.
    public static void Apply(HttpResponse response)
    {
        // STEP 1: old header, understood by every browser: "this page must never be put
        // inside a frame".
        response.Headers.XFrameOptions = "DENY";

        // STEP 2: modern header, same rule: no site, not even Rampart, may frame
        // the page.
        response.Headers.ContentSecurityPolicy = "frame-ancestors 'none'";
    }
    #endregion
}
