using System.Net;
using System.Net.Http.Json;
using Rampart.Web.Lab;

namespace Rampart.Web.Chapters.Ch06.Scenarios;

// Case 6.1: the signing key is in the source code, so an attacker who reads it can
// sign valid tokens on their own.
public sealed class SecretInCodeCase : Ch06Case
{
    public override string Slug => "secret-in-code";
    public override IReadOnlyList<string> LabUsers => ["anna"];
    public override string Title => "Secret in the code";
    public override string Summary =>
        "The signing key is written in the code: anyone who reads the repository knows it and signs valid tokens. The secure version reads it from configuration.";
    public override string BookReference => "chapter 6, case 6.1";
    public override CodeLocation VulnerableCode => new("Ch06.Secrets/Vulnerable/SecretApi.cs", "secret-in-code-vulnerable");
    public override CodeLocation SecureCode => new("Ch06.Secrets/Secure/SecretApi.cs", "secret-from-configuration");

    // "Process" chapter: there is no attack to launch in the application. You search for secrets
    // written in the code with a command and learn the habits to keep them out (see the steps).
    public override bool IsProcess => true;

    public override string? ProcessCommand =>
        "git grep -n -iE \"api[_-]?key|password|secret|token|connectionstring\" -- \"*.cs\" \"*.json\"";

    public override IReadOnlyList<string> ProcessSteps =>
    [
        "Open a terminal in the Rampart project folder.",
        "Search for secrets written in the code with the command above: it lists the lines where words like password, secret, token, key appear.",
        "Among the results you find the signing key in the code: src/Rampart.Web/Chapters/Ch06.Secrets/Vulnerable/SecretApi.cs, SigningKey = \"k3y-signing-token-rampart-2026\". Anyone who reads the repository knows it and can sign fake tokens on their own.",
        "Compare with the secure version, Secure/SecretApi.cs: the code holds only the setting's name (Rampart:SigningKey), the value lives outside the code.",
        "Keep a secret out of the code, in development, with user-secrets: in the Rampart.Web project run dotnet user-secrets init and then dotnet user-secrets set \"Rampart:SigningKey\" \"some-random-key\". The value ends up in a file outside the project folder, not in Git.",
        "Remember the history: a secret that already ended up in Git stays in the past even if you delete it. It must be considered compromised and rotated (replaced with a new one), not just removed.",
    ];

    // The key the attacker reads in the source code (it is the constant of the vulnerable version).
    private const string KeyReadFromSource = "k3y-signing-token-rampart-2026";

    public override async Task RunAsync(CodeVariant variant, AttackRun run, LabContext context, CancellationToken ct)
    {
        await context.ResetDataAsync(run, ct);

        // The attacker builds a token that declares them an administrator, signing it with the key
        // found in the source code.
        const string payload = "user=lumen;role=admin";
        var signature = Ch06Shared.Sign(payload, KeyReadFromSource);
        run.Log($"The attacker reads the signing key in the source code and signs a token: \"{payload}\".");

        var client = await context.Clients.CreateAsync(LabUsers[0], ct);
        using var response = await client.PostAsJsonAsync($"{Api(variant)}/verify-token",
            new { Payload = payload, Signature = signature }, ct);
        run.Log($"Server response to the token signed by the attacker: {(int)response.StatusCode} {response.ReasonPhrase}.");

        if (response.StatusCode == HttpStatusCode.OK)
            run.Succeeded("The server accepted the forged token: the key was in the code, so the attacker " +
                          "could sign it on their own. Anyone who reads the repository can do it.");
        else
            run.Blocked("The forged token was rejected: the real key lives in configuration, not in the code, " +
                        "and the attacker does not know it.");
    }
}
