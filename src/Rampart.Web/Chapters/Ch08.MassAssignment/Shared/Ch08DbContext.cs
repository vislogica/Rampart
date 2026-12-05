using Rampart.Web.Chapters.Ch08.Entities;
using Microsoft.EntityFrameworkCore;

namespace Rampart.Web.Chapters.Ch08;

// Chapter 8 uses EF Core instead of Dapper: mass assignment shows up mostly when
// a database entity is filled directly with the request data.
// The tables are the same as in the rest of the application.
public sealed class Ch08DbContext(DbContextOptions<Ch08DbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderLine> OrderLines => Set<OrderLine>();
    public DbSet<Product> Products => Set<Product>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<User>().ToTable("AppUser");
        model.Entity<Order>().ToTable("SalesOrder");
        model.Entity<OrderLine>().ToTable("OrderLine");
        model.Entity<Product>().ToTable("Product");
    }
}
