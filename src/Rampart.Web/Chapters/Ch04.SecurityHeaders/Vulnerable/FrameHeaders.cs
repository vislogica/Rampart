namespace Rampart.Web.Chapters.Ch04.Vulnerable;

// VULNERABLE VERSION. Deliberately insecure code, for the Lab only.
// Called just before each response is sent (see Infrastructure/FrameProtection.cs).
public static class FrameHeaders
{
    #region book: clickjacking-vulnerable
    // Case 4.1. ASP.NET Core protects Blazor pages and pages with a form on its own: it adds two
    // headers that forbid showing them inside another site. Here someone removed them, to be able
    // to show Rampart inside a partner's portal: now any site can frame the pages.
    public static void Apply(HttpResponse response)
    {
        // STEP 1: remove the old header, X-Frame-Options: SAMEORIGIN, which ASP.NET Core
        // adds to pages with a form.
        response.Headers.Remove("X-Frame-Options");

        // STEP 2: remove the modern header, Content-Security-Policy: frame-ancestors 'self',
        // which Blazor adds to every page.
        response.Headers.Remove("Content-Security-Policy");
    }
    #endregion
}
