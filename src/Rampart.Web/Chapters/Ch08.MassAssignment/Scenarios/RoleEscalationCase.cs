using Rampart.Web.Lab;

namespace Rampart.Web.Chapters.Ch08.Scenarios;

// Case 8.1: a portal customer adds "role" to the update of their profile.
public sealed class RoleEscalationCase : Ch08Case
{
    public override string Slug => "role-escalation";
    public override string Title => "Customer turned administrator";
    public override string Summary =>
        "You sign in to the portal as the customer Lumen Optics. You send your profile back to the API from the console, adding the field \"role\": 0, and the \"My profile\" page shows you as an administrator.";
    public override string BookReference => "chapter 8, case 8.1";
    public override CodeLocation VulnerableCode => new("Ch08.MassAssignment/Vulnerable/ProfileApi.cs", "profile-vulnerable");
    public override CodeLocation SecureCode => new("Ch08.MassAssignment/Secure/ProfileApi.cs", "profile-secure");

    private static readonly IReadOnlyList<string> Steps =
    [
        "After signing in you are on the \"My profile\" page as Lumen Optics: the role is \"Customer\". The page reads the data from the database every time it opens.",
        "Send your profile back to the API from the console (F12 › Console), as the edit page would, with a new name and also the `role` field set to 0 (Administrator). The line reads the profile again, changes the two fields and sends it back: `fetch('/account/profile').then(r=>r.json()).then(p=>fetch('/account/profile', {method:'PUT', headers:{'Content-Type':'application/json'}, body: JSON.stringify({...p, displayName:'Lumen Optics Inc.', role:0})})).then(r=>r.status)`. The number that appears is the server's answer: 204 accepted, 400 rejected.",
        "Reload \"My profile\" (F5) and look at name and role.",
        "Optional: to see what the profile API returns, `fetch('/account/profile').then(r=>r.json()).then(console.log)`. To see the menu of the new role, from the menu at the top right choose \"Sign in as…\" › Lumen Optics: the role in the menu is read at sign-in time.",
    ];

    public override ManualTrial Trial => new(
        Username: "lumen",
        StartPath: "/account",
        Vulnerable: new TrialInstructions(
            Steps,
            Expected: "The PUT answers 204 and, after F5, \"My profile\" shows the new name and the role \"Administrator\". The optional read also shows passwordHash, role and isActive; after \"Sign in as…\" the menu shows the business app, \"Users\" and \"Settings\".",
            Proves: "The server copies into the database every field that arrived in the JSON, including those the page does not show: a customer picks their own role.",
            Breakpoint: new BreakpointHint(
                File: "Chapters/Ch08.MassAssignment/Vulnerable/ProfileApi.cs",
                Line: "on the `db.Users.Update(changes);` line, in the `profile-vulnerable` region",
                Watch:
                [
                    "`changes.Role` is `Admin`: the field came from the JSON and ends up in the saved entity.",
                ])),
        Secure: new TrialInstructions(
            Steps,
            Expected: "The PUT answers 400 because the role field is not allowed: after F5 \"My profile\" still shows the old name and the role \"Customer\". The optional read returns only displayName and email.",
            Proves: "The secure version uses request and response classes (DTOs) with only the allowed fields: role and password neither go out nor come in.",
            Breakpoint: new BreakpointHint(
                File: "Chapters/Ch08.MassAssignment/Secure/ProfileApi.cs",
                Line: "on the line that reads the user from the database, in the `profile-secure` region",
                Watch:
                [
                    "With the role field in the JSON the breakpoint is not hit: the request is rejected earlier, when the JSON becomes an `UpdateProfileRequest`.",
                    "Remove `role:0` from the console line and try again: now it stops, and `request` contains only name and email.",
                ])));

    public override Task RunAsync(CodeVariant variant, AttackRun run, LabContext context, CancellationToken ct)
    {
        run.Failed("This case is tried by hand: follow the steps on the chapter page.");
        return Task.CompletedTask;
    }
}
