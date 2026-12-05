using Dapper;
using Rampart.Web.Data;
using Rampart.Web.Domain;
using Rampart.Web.Infrastructure;

namespace Rampart.Web.Chapters.Ch12;

// The plumbing of the two chapter 12 cases, the same for both versions: it is not code shown in the
// book. The versions differ only in how they compute the password hash or the reset code.

// The "Add a user" form of the /users page (case 12.1).
public sealed class NewUserForm
{
    public string? Username { get; set; }
    public string? DisplayName { get; set; }
    public string? Password { get; set; }
}

// The "Send the reset code" form: the users checked in the table (case 12.2).
public sealed class ResetForm
{
    public int[] UserIds { get; set; } = [];
}

public sealed class Ch12Users(DbConnectionFactory factory, IEmailSender mail)
{
    // Adds an operator with the hash already computed, then goes back to the users page.
    public async Task<IResult> CreateAsync(NewUserForm form, string passwordHash)
    {
        string username = (form.Username ?? "").Trim();
        if (username.Length == 0 || string.IsNullOrEmpty(form.Password))
            return Results.LocalRedirect("/users?error=" + Uri.EscapeDataString("Username and password are required."));

        await using var db = await factory.OpenAsync();
        bool exists = await db.ExecuteScalarAsync<long>("SELECT COUNT(*) FROM AppUser WHERE Username = @username;", new { username }) > 0;
        if (exists)
            return Results.LocalRedirect("/users?error=" + Uri.EscapeDataString($"The username {username} already exists."));

        await db.ExecuteAsync(
            """
            INSERT INTO AppUser (Username, DisplayName, Email, PasswordHash, Role, CustomerId, IsActive)
            VALUES (@username, @displayName, @email, @passwordHash, @role, NULL, 1);
            """,
            new
            {
                username,
                displayName = string.IsNullOrWhiteSpace(form.DisplayName) ? username : form.DisplayName.Trim(),
                email = $"{username}@paperco.example",
                passwordHash,
                role = (int)UserRole.Operator,
            });
        return Results.LocalRedirect("/users?result=saved");
    }

    // Sends every selected user an email with their reset code, in the fake mailbox.
    public async Task<IResult> SendResetCodesAsync(int[] userIds, Func<int, string> codeFor)
    {
        if (userIds.Length == 0)
            return Results.LocalRedirect("/users?error=" + Uri.EscapeDataString("Select at least one user."));

        await using var db = await factory.OpenAsync();
        var users = await db.QueryAsync<(int Id, string DisplayName, string Email)>(
            "SELECT Id, DisplayName, Email FROM AppUser WHERE Id IN @userIds;", new { userIds });
        int sent = 0;
        foreach (var user in users)
        {
            string code = codeFor(user.Id);
            await mail.SendAsync(user.Email, "Your code to reset your password",
                $"Hi {user.DisplayName},\n\nyour code to reset your password is: {code}\n\n" +
                "If you did not ask for it, ignore this message.");
            sent++;
        }
        return Results.LocalRedirect($"/users?sent={sent}");
    }
}
