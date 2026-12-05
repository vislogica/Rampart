using System.Data.Common;
using Rampart.Web.Auth;
using Rampart.Web.Chapters.Ch09;
using Rampart.Web.Lab;

namespace Rampart.Web.Chapters.Ch18;

// Chapter 18 — Insecure deserialization and XXE.
//   POST /import/xml    "Import a customer from XML", Customers page     (case 18.1, XXE)
//   POST /import/json   "Import an order from a file", Orders page       (case 18.2, deserialization)
// Registered once per version: the one chosen by the trial cookie answers, outside a
// trial the secure one. The attack files are downloaded from /lab/file/... (see below).
public sealed class Ch18Module : ILabChapterModule
{
    public int Chapter => 18;

    public void AddServices(IServiceCollection services)
    {
        services.AddSingleton<Ch18Imports>();
        services.AddSingleton<ILabCase, Scenarios.XxeCase>();
        services.AddSingleton<ILabCase, Scenarios.UnsafeDeserializationCase>();
    }

    public void MapEndpoints(IEndpointRouteBuilder app)
    {
        // The file DangerousType leaves behind (case 18.2) goes next to the database, like those of chapter 9.
        Vulnerable.DangerousType.EvidenceFolder = app.ServiceProvider.GetRequiredService<DocumentStore>().DataFolder;

        Vulnerable.ImportApi.MapXml(app.MapTrialVariant(Chapter, "xxe", CodeVariant.Vulnerable)
            .MapGroup("").RequireAuthorization(Policies.Staff));
        Secure.ImportApi.MapXml(app.MapTrialVariant(Chapter, "xxe", CodeVariant.Secure)
            .MapGroup("").RequireAuthorization(Policies.Staff));
        Vulnerable.ImportApi.MapJson(app.MapTrialVariant(Chapter, "unsafe-deserialization", CodeVariant.Vulnerable)
            .MapGroup("").RequireAuthorization(Policies.Staff));
        Secure.ImportApi.MapJson(app.MapTrialVariant(Chapter, "unsafe-deserialization", CodeVariant.Secure)
            .MapGroup("").RequireAuthorization(Policies.Staff));

        // 18.1 The attack file: a customer whose name is an external entity pointing to the Lab's
        // FAKE confidential file (the same as in chapter 9), next to the database.
        app.MapGet("/lab/file/customer.xml", (DocumentStore store) =>
        {
            string secret = new Uri(Path.Combine(store.DataFolder, Ch09Module.SecretFileName)).AbsoluteUri;
            string xml =
                $"""
                <?xml version="1.0" encoding="utf-8"?>
                <!DOCTYPE customer [
                  <!ENTITY secret SYSTEM "{secret}">
                ]>
                <customer>
                  <name>&secret;</name>
                </customer>
                """;
            return Results.File(System.Text.Encoding.UTF8.GetBytes(xml), "application/xml", "customer.xml");
        }).RequireAuthorization(Policies.Staff);

        // 18.2 The attack file: instead of an order, it asks to build the DangerousType class.
        app.MapGet("/lab/file/order.json", () =>
        {
            string json = $$"""{"$type":"{{typeof(Vulnerable.DangerousType).FullName}}, Rampart.Web"}""";
            return Results.File(System.Text.Encoding.UTF8.GetBytes(json), "application/json", "order.json");
        }).RequireAuthorization(Policies.Staff);
    }

    // On every data reset, the file DangerousType left in a previous trial is removed.
    public Task InitializeDatabaseAsync(DbConnection db, DbTransaction tx, CancellationToken ct)
    {
        string dataFolder = Path.GetDirectoryName(DocumentStore.RootFor(db.ConnectionString))!;
        string evidence = Path.Combine(dataFolder, Vulnerable.DangerousType.EvidenceFileName);
        try { File.Delete(evidence); } catch (IOException) { }
        return Task.CompletedTask;
    }
}
