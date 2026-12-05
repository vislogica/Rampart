using System.Data.Common;

namespace Rampart.Web.Lab;

// Each chapter is a module: it registers its services, its addresses
// (vulnerable version and secure version) and, when needed, its tables.
// Program.cs finds on its own every class that implements this interface.
public interface ILabChapterModule
{
    int Chapter { get; }

    void AddServices(IServiceCollection services);

    void MapEndpoints(IEndpointRouteBuilder app);

    Task InitializeDatabaseAsync(DbConnection db, DbTransaction tx, CancellationToken ct) => Task.CompletedTask;
}
