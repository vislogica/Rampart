using Microsoft.AspNetCore.Mvc;

namespace Rampart.Web.Chapters.Ch12.Vulnerable;

// VULNERABLE VERSION. The actions of the /users page used by the two chapter 12 cases. The line
// that matters lives in the WeakPasswordHashing and WeakToken classes; here there is only the address that uses them.
public static class PasswordApi
{
    // Case 12.1: "Add a user". The password is saved as an MD5 hash.
    public static void MapCreateUser(RouteGroupBuilder group)
    {
        group.MapPost("/users/new", async ([FromForm] NewUserForm form, Ch12Users users) =>
        {
            string hash = WeakPasswordHashing.Hash(form.Password ?? "");
            return await users.CreateAsync(form, hash);
        });
    }

    // Case 12.2: "Send the reset code" to the selected users. The codes come from System.Random,
    // with the time of the request as the seed.
    public static void MapSendResetCodes(RouteGroupBuilder group)
    {
        group.MapPost("/users/reset-password", async ([FromForm] ResetForm form, Ch12Users users) =>
        {
            long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            return await users.SendResetCodesAsync(form.UserIds, _ => WeakToken.Create(now));
        });
    }
}
