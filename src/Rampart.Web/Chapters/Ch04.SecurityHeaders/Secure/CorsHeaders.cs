namespace Rampart.Web.Chapters.Ch04.Secure;

// SECURE VERSION.
// Decides which sites may read the portal summary (see Infrastructure/PortalEndpoints.cs).
public static class CorsHeaders
{
    // The only site allowed to read the summary: the public Paper & Co. website.
    private const string AllowedOrigin = "https://www.paperco.example";

    #region book: cors-secure
    // Case 4.2. Only the allowed origin gets an answer: any other site does not receive permission
    // to read the data.
    public static void Apply(HttpContext http)
    {
        // STEP 1: read which site the request comes from (the Origin header).
        string origin = http.Request.Headers.Origin.ToString();

        // STEP 2: permission is given only if the site is exactly the allowed one. For any
        // other site nothing is added, and the browser does not let it read the response.
        bool originIsAllowed = origin == AllowedOrigin;
        if (originIsAllowed)
        {
            http.Response.Headers.AccessControlAllowOrigin = AllowedOrigin;
            http.Response.Headers.AccessControlAllowCredentials = "true";
        }
    }
    #endregion
}
