using Rampart.Web.Lab;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Rampart.Tests;

// Starts Rampart in memory, with its own SQLite database in a temporary folder.
public class RampartFactory : WebApplicationFactory<Program>
{
    private readonly string _databasePath =
        Path.Combine(Path.GetTempPath(), "rampart-tests", $"{Guid.NewGuid():N}.db");

    // Tests can add services, for example a fake Lab case.
    public Action<IServiceCollection>? ExtraServices { get; init; }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:Rampart", $"Data Source={_databasePath}");
        builder.ConfigureServices(services =>
        {
            // In the tests the Lab attacks go through the in-memory server, not the network.
            services.RemoveAll<ILabClientFactory>();
            services.AddSingleton<ILabClientFactory>(new TestLabClientFactory(this));
            ExtraServices?.Invoke(services);
        });
    }

    // "Browser-like" client: https, cookies kept, redirects not followed.
    public HttpClient CreateBrowserClient() => CreateClient(new WebApplicationFactoryClientOptions
    {
        BaseAddress = new Uri("https://localhost"),
        AllowAutoRedirect = false,
        HandleCookies = true,
    });

    public async Task<HttpClient> CreateClientAsAsync(string username)
    {
        var client = CreateBrowserClient();
        await LabLogin.LoginAsync(client, username, Rampart.Web.Data.SeedData.DemoPassword);
        return client;
    }

    private sealed class TestLabClientFactory(RampartFactory factory) : ILabClientFactory
    {
        public async Task<HttpClient> CreateAsync(string? username, CancellationToken ct = default) =>
            username is null ? factory.CreateBrowserClient() : await factory.CreateClientAsAsync(username);
    }
}
