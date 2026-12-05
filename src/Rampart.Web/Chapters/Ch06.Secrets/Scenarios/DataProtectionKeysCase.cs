using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;
using Rampart.Web.Lab;

namespace Rampart.Web.Chapters.Ch06.Scenarios;

// Caso 6.2: senza una posizione stabile per le chiavi di Data Protection, un token protetto non
// sopravvive al riavvio dell'applicazione. Qui due istanze simulano due avvii (o due server).
public sealed class DataProtectionKeysCase : Ch06Case
{
    public override string Slug => "data-protection-keys";
    public override string Title => "Chiavi di Data Protection effimere";
    public override string Summary =>
        "Le chiavi che firmano i cookie di sessione: dove le salva ASP.NET Core, cosa succede se cambiano a un riavvio, come fissarle in un luogo stabile e condiviso.";
    public override string BookReference => "capitolo 6, caso 6.2";
    public override CodeLocation VulnerableCode => new("Ch06.Secrets/Vulnerable/KeyRingConfig.cs", "chiavi-effimere-vulnerabile");
    public override CodeLocation SecureCode => new("Ch06.Secrets/Secure/DataProtectionConfig.cs", "chiavi-persistenti");

    // Capitolo "di processo": si guarda dove vivono le chiavi e si osserva l'effetto di un riavvio.
    public override bool IsProcess => true;

    public override IReadOnlyList<string> ProcessSteps =>
    [
        "Avvia Rampart ed entra, per esempio come anna.",
        "Apri la cartella dove ASP.NET Core salva le chiavi di Data Protection: su Windows %LOCALAPPDATA%\\ASP.NET\\DataProtection-Keys. Trovi dei file key-....xml: sono le chiavi che firmano il tuo cookie di sessione.",
        "Riavvia Rampart e ricarica la pagina: resti collegato, perché le chiavi erano salvate su disco e non sono cambiate.",
        "Simula il caso vulnerabile: ferma Rampart, rinomina quella cartella (come se le chiavi non ci fossero più), riavvia e ricarica. Ora sei stato buttato fuori: chiavi nuove, il vecchio cookie non vale più. È ciò che succede quando non c'è una posizione stabile, tipico nei container senza un volume dedicato.",
        "Per fissare le chiavi in modo esplicito e condividerle tra più server, usa PersistKeysToFileSystem e SetApplicationName: è la versione corretta in src/Rampart.Web/Chapters/Ch06.Secrets/Secure/DataProtectionConfig.cs.",
    ];

    public override Task RunAsync(CodeVariant variant, AttackRun run, LabContext context, CancellationToken ct)
    {
        var root = Path.Combine(Path.GetTempPath(), "rampart-ch06", Guid.NewGuid().ToString("N"));
        // Versione corretta: le due istanze usano la stessa cartella (posizione stabile e condivisa).
        // Versione vulnerabile: cartelle diverse, come due avvii/server senza chiavi condivise.
        var folderA = Path.Combine(root, "a");
        var folderB = variant == CodeVariant.Secure ? folderA : Path.Combine(root, "b");

        const string payload = "sessione-di-ottica-lumen";
        var first = Ch06Shared.BuildProtection(folderA).CreateProtector("sessione");
        var token = first.Protect(payload);
        run.Log("Un token di sessione viene protetto all'avvio dell'applicazione.");

        run.Log(variant == CodeVariant.Secure
            ? "L'applicazione si riavvia, ma le chiavi sono salvate in una cartella stabile e condivisa."
            : "L'applicazione si riavvia e genera chiavi nuove (nessuna posizione stabile per quelle vecchie).");
        var second = Ch06Shared.BuildProtection(folderB).CreateProtector("sessione");

        try
        {
            var read = second.Unprotect(token);
            run.Log($"Dopo il riavvio, il token viene riletto correttamente: \"{read}\".");
            run.Blocked("Il token sopravvive al riavvio: le chiavi erano in un luogo stabile, gli utenti restano collegati.");
        }
        catch (CryptographicException)
        {
            run.Log("Dopo il riavvio, il token non è più leggibile: le chiavi sono cambiate.");
            run.Succeeded("Il token non vale più dopo il riavvio: con chiavi effimere, a ogni riavvio tutti gli utenti " +
                          "vengono buttati fuori e i token antiforgery già emessi smettono di funzionare.");
        }

        try { Directory.Delete(root, recursive: true); } catch { /* pulizia best-effort */ }
        return Task.CompletedTask;
    }
}
