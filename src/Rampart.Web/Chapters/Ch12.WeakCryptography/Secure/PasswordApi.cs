using Microsoft.AspNetCore.Mvc;

namespace Rampart.Web.Chapters.Ch12.Secure;

// SECURE VERSION. The same actions as the vulnerable version, using the functions designed for
// secrets (PasswordHashing with PBKDF2 and salt, ResetToken with RandomNumberGenerator).
public static class PasswordApi
{
    // Case 12.1: "Add a user". The password is saved with PBKDF2 and a random salt.
    public static void MapCreateUser(RouteGroupBuilder group)
    {
        group.MapPost("/users/new", async ([FromForm] NewUserForm form, Ch12Users users) =>
        {
            string hash = PasswordHashing.Hash(form.Password ?? "");
            return await users.CreateAsync(form, hash);
        });
    }

    // Case 12.2: "Send the reset code" to the selected users, a cryptographic code for each one.
    public static void MapSendResetCodes(RouteGroupBuilder group)
    {
        group.MapPost("/users/reset-password", async ([FromForm] ResetForm form, Ch12Users users) =>
            await users.SendResetCodesAsync(form.UserIds, _ => ResetToken.Create().Token));
    }
}
