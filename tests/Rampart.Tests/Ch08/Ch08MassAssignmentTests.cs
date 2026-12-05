using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Dapper;
using Rampart.Web.Data;
using Rampart.Web.Lab;
using Microsoft.Extensions.DependencyInjection;

namespace Rampart.Tests.Ch08;

// Capitolo 8 — Mass assignment e overposting.
// Ogni prova rifà quello che fa il lettore dal browser: inizia la prova (così il Laboratorio sa quale
// versione del codice usare), entra come Ottica Lumen e fa quello che fa lui: per il profilo (8.1) chiama
// l'API come dalla console, per la riga d'ordine (8.2) apre la pagina di conferma e invia il suo modulo.
public class Ch08MassAssignmentTests
{
    // 8.1: nella versione vulnerabile il campo "role" passa e il cliente diventa amministratore.
    [Fact]
    public async Task Role_field_is_ignored_only_in_the_secure_version()
    {
        Assert.Equal((HttpStatusCode.NoContent, 0L), await SendRoleAsync(CodeVariant.Vulnerable));
        Assert.Equal((HttpStatusCode.BadRequest, 2L), await SendRoleAsync(CodeVariant.Secure));
    }

    // 8.1: la pagina «Il mio profilo» legge il ruolo dal database: dopo l'attacco riuscito dice «Amministratore».
    [Fact]
    public async Task Profile_page_shows_the_new_role_after_the_vulnerable_update()
    {
        using var factory = new RampartFactory();
        var lumen = await StartTrialAsLumenAsync(factory, "role-escalation", CodeVariant.Vulnerable);
        Assert.Contains("Cliente", await lumen.GetStringAsync("/account"));

        var profile = await lumen.GetFromJsonAsync<JsonObject>("/account/profile");
        profile!["role"] = 0;
        using var response = await lumen.PutAsJsonAsync("/account/profile", profile);

        Assert.Contains("Amministratore", await lumen.GetStringAsync("/account"));
    }

    // 8.1: la versione vulnerabile restituisce anche l'hash della password; la corretta solo nome ed e-mail.
    [Fact]
    public async Task Profile_exposes_the_password_hash_only_in_the_vulnerable_version()
    {
        Assert.Contains("passwordHash", await ReadProfileFieldsAsync(CodeVariant.Vulnerable));
        Assert.Equal(["displayName", "email"], await ReadProfileFieldsAsync(CodeVariant.Secure));
    }

    // 8.2: nella versione vulnerabile il prezzo scritto dal cliente finisce nell'ordine; nella corretta
    // la riga entra lo stesso, ma al prezzo di listino.
    [Fact]
    public async Task Client_price_is_ignored_only_in_the_secure_version()
    {
        Assert.Equal(0.01m, await SendClientPriceAsync(CodeVariant.Vulnerable));
        Assert.Equal(64.00m, await SendClientPriceAsync(CodeVariant.Secure));
    }

    // Fuori da una prova risponde la versione corretta.
    [Fact]
    public async Task Outside_a_trial_the_secure_version_answers()
    {
        using var factory = new RampartFactory();
        var lumen = factory.CreateBrowserClient();
        await LabLogin.LoginAsync(lumen, "lumen", SeedData.DemoPassword);

        var profile = await lumen.GetFromJsonAsync<JsonObject>("/account/profile");

        Assert.Equal(["displayName", "email"], profile!.Select(p => p.Key));
    }

    private static async Task<string[]> ReadProfileFieldsAsync(CodeVariant variant)
    {
        using var factory = new RampartFactory();
        var lumen = await StartTrialAsLumenAsync(factory, "role-escalation", variant);
        var profile = await lumen.GetFromJsonAsync<JsonObject>("/account/profile");
        return profile!.Select(p => p.Key).ToArray();
    }

    // 8.1 — si legge il profilo, si rimanda con "role": 0; ritorna la risposta e il ruolo nel database.
    private static async Task<(HttpStatusCode, long)> SendRoleAsync(CodeVariant variant)
    {
        using var factory = new RampartFactory();
        var lumen = await StartTrialAsLumenAsync(factory, "role-escalation", variant);

        var profile = await lumen.GetFromJsonAsync<JsonObject>("/account/profile");
        profile!["displayName"] = "Ottica Lumen S.n.c.";
        profile["role"] = 0;
        using var response = await lumen.PutAsJsonAsync("/account/profile", profile);

        long role = await QueryAsync<long>(factory, "SELECT Role FROM AppUser WHERE Username = 'lumen';");
        return (response.StatusCode, role);
    }

    // 8.2 — ordine 5 (ORD-2026-0105) di Ottica Lumen: la pagina di conferma aperta con prezzo=0.01 nell'indirizzo,
    // poi «Conferma». Ritorna il prezzo con cui la riga dei 50 toner è finita nell'ordine.
    private static async Task<decimal> SendClientPriceAsync(CodeVariant variant)
    {
        using var factory = new RampartFactory();
        var lumen = await StartTrialAsLumenAsync(factory, "client-price", variant);

        var page = await lumen.GetStringAsync("/portal/carrello?ordine=5&prodotto=2&descrizione=Toner+nero+per+stampante+laser&quantita=50&prezzo=0.01");
        var field = (string name) => WebUtility.HtmlDecode(Regex.Match(page, $"""name="{name}"[^>]*?value="(?<v>[^"]*)"|value="(?<v>[^"]*)"[^>]*?name="{name}" """).Groups["v"].Value);
        using var response = await lumen.PostAsync("/portal/api/orders/5/lines", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = field("__RequestVerificationToken"),
            ["ProductId"] = field("ProductId"),
            ["Description"] = field("Description"),
            ["Quantity"] = field("Quantity"),
            ["UnitPrice"] = field("UnitPrice"),
        }));
        Assert.Contains("esito=salvato", response.Headers.Location?.OriginalString);

        return await QueryAsync<decimal>(factory, "SELECT UnitPrice FROM OrderLine WHERE OrderId = 5 AND Quantity = 50;");
    }

    private static async Task<T> QueryAsync<T>(RampartFactory factory, string sql)
    {
        await using var db = await factory.Services.GetRequiredService<DbConnectionFactory>().OpenAsync();
        return await db.ExecuteScalarAsync<T>(sql) ?? throw new InvalidOperationException("Nessun valore.");
    }

    // "Inizia la prova" nella pagina del capitolo, poi l'accesso come Ottica Lumen.
    private static async Task<HttpClient> StartTrialAsLumenAsync(RampartFactory factory, string caseSlug, CodeVariant variant)
    {
        var client = factory.CreateBrowserClient();
        var token = await LabLogin.GetAntiforgeryTokenAsync(client);
        using var start = await client.PostAsync("/lab/prova/inizia", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["Chapter"] = "8",
            ["CaseSlug"] = caseSlug,
            ["Variant"] = variant.ToString(),
        }));
        Assert.Equal(HttpStatusCode.Redirect, start.StatusCode);
        await LabLogin.LoginAsync(client, "lumen", SeedData.DemoPassword);
        return client;
    }
}
