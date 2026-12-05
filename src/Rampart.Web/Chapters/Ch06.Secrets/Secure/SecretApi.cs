namespace Rampart.Web.Chapters.Ch06.Secure;

// SECURE VERSION.
public static class SecretApi
{
    #region book: secret-from-configuration
    // The code holds only the NAME of the setting, never the value. The key is read from
    // configuration (environment variables, user-secrets, a secrets manager): whoever reads the
    // source code does not know it, so they cannot sign valid tokens.
    public static void Map(RouteGroupBuilder group)
    {
        group.MapPost("/verify-token", (SignedToken token, IConfiguration configuration) =>
        {
            // STEP 1: the key is read from configuration. The code holds only its name.
            string? signingKey = configuration["Rampart:SigningKey"];

            // STEP 2: if the key is not configured, stop, instead of using a fallback one.
            if (signingKey is null)
            {
                throw new InvalidOperationException("The 'Rampart:SigningKey' key is not configured.");
            }

            // STEP 3: compute the signature the token should have.
            string expectedSignature = Ch06Shared.Sign(token.Payload, signingKey);

            // STEP 4: compare it with the signature that arrived in the token.
            bool signatureIsValid = expectedSignature == token.Signature;
            if (!signatureIsValid)
            {
                return Results.Unauthorized();
            }

            // STEP 5: right signature: the token is accepted.
            IResult response = Results.Ok(new { accepted = true });
            return response;
        });
    }
    #endregion
}
