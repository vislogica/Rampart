using Rampart.Web.Domain;

namespace Rampart.Web.Chapters.Ch03;

// The outcome of a sign-in attempt (case 3.1): the user if the password is right,
// otherwise no user, with a flag saying whether the name is locked after too many failures.
public sealed record LoginResult(AppUser? User, bool TooManyAttempts)
{
    public static readonly LoginResult WrongPassword = new(null, false);
    public static readonly LoginResult Blocked = new(null, true);

    public static LoginResult Success(AppUser user) => new(user, false);
}
