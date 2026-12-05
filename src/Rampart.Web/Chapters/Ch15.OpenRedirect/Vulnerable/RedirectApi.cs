using Rampart.Web.Auth;
using Rampart.Web.Domain;
using Rampart.Web.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace Rampart.Web.Chapters.Ch15.Vulnerable;

// VERSIONE VULNERABILE. Codice volutamente insicuro, solo per il Laboratorio.
public static class RedirectApi
{
    #region book: open-redirect-vulnerable
    // Caso 15.1. Il login di Rampart, dopo aver verificato nome utente e password, rimanda l'utente
    // alla pagina che voleva aprire: ReturnUrl, il campo nascosto del modulo di accesso.
    // Qui si torna a ReturnUrl così com'è, anche se porta fuori dal sito.
    public static IResult RedirectAfterLogin(string? returnUrl)
    {
        // STEP 1: nessun indirizzo di ritorno: si va alla home.
        string target = returnUrl ?? "/";

        // STEP 2: si manda il browser all'indirizzo di ritorno, qualunque sia.
        // Con ReturnUrl = https://localhost:5002/session-expired l'utente esce da Rampart.
        IResult response = Results.Redirect(target);
        return response;
    }
    #endregion

    public static void MapForgotPassword(RouteGroupBuilder group)
    {
        #region book: host-header-vulnerable
        // Caso 15.2. Il link di reset si costruisce con il nome host preso dalla richiesta
        // (qui l'intestazione X-Forwarded-Host). Un attaccante lo falsifica e il link, in
        // un'email autentica, punta al suo server.
        group.MapPost("/forgot-password", async ([FromForm] ForgotPasswordForm form, HttpRequest http,
            UserStore users, IEmailSender mail) =>
        {
            // STEP 1: si cerca l'utente. Se non esiste si risponde allo stesso modo, per non
            // rivelare quali nomi utente esistono.
            AppUser? user = await users.FindByUsernameAsync(form.Username ?? "");
            if (user is null)
            {
                return Results.LocalRedirect("/lost-password?sent=1");
            }

            // STEP 2: il nome del sito si prende dalla richiesta: prima da X-Forwarded-Host, che
            // l'attaccante può scrivere come vuole, altrimenti dall'header Host.
            string? forwardedHost = http.Headers["X-Forwarded-Host"].FirstOrDefault();
            string host = forwardedHost ?? http.Host.Value!;

            // STEP 3: il link di reset punta a quel sito, anche se è quello dell'attaccante.
            string link = $"https://{host}/reset-password?token={Guid.NewGuid():N}";

            // STEP 4: l'email parte davvero da Rampart, quindi l'utente si fida e clicca.
            string body = $"Ciao {user.DisplayName},\n\nper reimpostare la password apri questo link:\n{link}";
            await mail.SendAsync(user.Email, "Reimposta la password", body);
            return Results.LocalRedirect("/lost-password?sent=1");
        }).DisableAntiforgery();
        #endregion
    }
}
