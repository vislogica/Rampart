namespace Rampart.Web.Chapters.Ch14;

// Data shared by the two chapter 14 cases.

#region book: sensitive-field
// A label to put on fields that must never end up in the log.
[AttributeUsage(AttributeTargets.Property)]
public sealed class SensitiveAttribute : Attribute
{
}

// The sign-in request: the password is marked as sensitive.
public sealed record LoginAttemptRequest(string Username, [property: Sensitive] string Password);
#endregion
