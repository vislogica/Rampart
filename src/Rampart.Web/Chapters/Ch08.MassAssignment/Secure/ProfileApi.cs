using System.Security.Claims;
using Rampart.Web.Auth;
using Rampart.Web.Chapters.Ch08.Entities;
using Microsoft.EntityFrameworkCore;

namespace Rampart.Web.Chapters.Ch08.Secure;

// SECURE VERSION.
public static class ProfileApi
{
    public static void Map(RouteGroupBuilder group)
    {
        #region book: profile-secure
        // Read: return only the fields the page shows.
        group.MapGet("/profile", async (ClaimsPrincipal principal, Ch08DbContext db) =>
        {
            // STEP 1: prepare the read of the signed-in user.
            int? userId = principal.GetUserId();
            IQueryable<User> currentUserQuery = db.Users.Where(u => u.Id == userId);

            // STEP 2: take only name and email, inside a ProfileResponse.
            // Password, role and status never leave the server.
            IQueryable<ProfileResponse> profileQuery = currentUserQuery.Select(u => new ProfileResponse(u.DisplayName, u.Email));
            ProfileResponse? profile = await profileQuery.SingleOrDefaultAsync();
            if (profile is null)
            {
                return Results.NotFound();
            }

            // STEP 3: return the reduced profile.
            IResult response = Results.Ok(profile);
            return response;
        });

        // Update: the request has only the allowed fields and they are copied one by one.
        group.MapPut("/profile", async (UpdateProfileRequest request, ClaimsPrincipal principal, Ch08DbContext db) =>
        {
            // STEP 1: name and email are required.
            bool displayNameMissing = string.IsNullOrWhiteSpace(request.DisplayName);
            bool emailMissing = string.IsNullOrWhiteSpace(request.Email);
            if (displayNameMissing || emailMissing)
            {
                return Results.Problem(detail: "Name and email are required.", statusCode: StatusCodes.Status400BadRequest);
            }

            // STEP 2: read the signed-in user from the database.
            int? userId = principal.GetUserId();
            User user = await db.Users.SingleAsync(u => u.Id == userId);

            // STEP 3: copy only the allowed fields, one by one. Role, password and status
            // are not touched: they are not even in the request.
            string newDisplayName = request.DisplayName.Trim();
            string newEmail = request.Email.Trim();
            user.DisplayName = newDisplayName;
            user.Email = newEmail;

            // STEP 4: EF Core updates only the changed columns.
            await db.SaveChangesAsync();
            IResult response = Results.NoContent();
            return response;
        });
        #endregion
    }
}
