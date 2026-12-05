namespace Rampart.Web.Chapters.Ch06.Vulnerable;

// VULNERABLE VERSION. Deliberately insecure code, for the Lab only.
public static class SecretApi
{
    #region book: secret-in-code-vulnerable
    // The key used to sign the tokens is written directly in the code. Anyone who reads the
    // source (the Git repository, even an internal one) knows it, and can sign valid tokens on their own.
    public const string SigningKey = "k3y-signing-token-rampart-2026";

    public static void Map(RouteGroupBuilder group)
    {
        // Accepts a token if its signature matches the one computed with the key.
        group.MapPost("/verify-token", (SignedToken token) =>
        {
            // STEP 1: compute the signature the token should have, with the key written in the code.
            string expectedSignature = Ch06Shared.Sign(token.Payload, SigningKey);

            // STEP 2: compare it with the signature that arrived in the token.
            bool signatureIsValid = expectedSignature == token.Signature;
            if (!signatureIsValid)
            {
                return Results.Unauthorized();
            }

            // STEP 3: right signature: the token is accepted.
            IResult response = Results.Ok(new { accepted = true });
            return response;
        });
    }
    #endregion
}
