using System.Security.Claims;
using Rampart.Web.Auth;
using Rampart.Web.Chapters.Ch08.Entities;

namespace Rampart.Web.Chapters.Ch08.Vulnerable;

// VULNERABLE VERSION. Deliberately insecure code, for the Lab only.
// The signed-in user's profile: the page reads it, the user changes name and email,
// the page sends it back.
public static class ProfileApi
{
    public static void Map(RouteGroupBuilder group)
    {
        #region book: profile-vulnerable
        // Read: return the database entity as is, with every column.
        group.MapGet("/profile", async (ClaimsPrincipal principal, Ch08DbContext db) =>
        {
            // STEP 1: read the signed-in user from the database, with every column.
            int? userId = principal.GetUserId();
            User? user = await db.Users.FindAsync(userId);
            if (user is null)
            {
                return Results.NotFound();
            }

            // STEP 2: return the entity as is: the response also includes
            // passwordHash, role and isActive, which the page does not show but the client receives.
            IResult response = Results.Ok(user);
            return response;
        });

        // Update: the request JSON fills the User entity directly.
        group.MapPut("/profile", async (User changes, ClaimsPrincipal principal, Ch08DbContext db) =>
        {
            // Note: "changes" contains ALL the fields the client sent in the JSON, including
            // those the page does not show. For example "role": 0 (Admin).

            // STEP 1: force the user's number: you change only your own profile...
            int? userId = principal.GetUserId();
            changes.Id = userId!.Value;

            // STEP 2: ...but Update saves ALL the columns of changes. If changes.Role is Admin,
            // the user becomes an administrator.
            db.Users.Update(changes);
            await db.SaveChangesAsync();

            // STEP 3: answer "done", with no content.
            IResult response = Results.NoContent();
            return response;
        });
        #endregion
    }
}
