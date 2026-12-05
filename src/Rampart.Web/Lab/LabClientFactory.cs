using System.Net;
using System.Text.RegularExpressions;
using Rampart.Web.Data;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;

namespace Rampart.Web.Lab;

// Creates an HTTP client that talks to Rampart itself, as a browser would:
// the Lab attacks go through the same doors as a real request.
public interface ILabClientFactory
{
    // username null = anonymous visitor; otherwise the client signs in as that user.
    Task<HttpClient> CreateAsync(string? username, CancellationToken ct = default);
}

public sealed class LabClientFactory(IServer server) : ILabClientFactory
{
    public async Task<HttpClient> CreateAsync(string? username, CancellationToken ct = default)
    {
        var handler = new SocketsHttpHandler
        {
            CookieContainer = new CookieContainer(),
            AllowAutoRedirect = false,   // attacks must see redirects, not follow them
        };
        var client = new HttpClient(handler) { BaseAddress = OwnAddress() };
        if (username is not null)
            await LabLogin.LoginAsync(client, username, SeedData.DemoPassword, ct);
        return client;
    }

    // The address Rampart listens on; https is preferred.
    private Uri OwnAddress()
    {
        var addresses = server.Features.Get<IServerAddressesFeature>()?.Addresses ?? [];
        var chosen = addresses.FirstOrDefault(a => a.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                     ?? addresses.FirstOrDefault()
                     ?? throw new InvalidOperationException("Application address not available.");
        // "https://[::]:5001" or "https://+:5001" are not addresses you can connect to: localhost is used.
        var uri = new Uri(chosen.Replace("://+", "://localhost").Replace("://*", "://localhost").Replace("://[::]", "://localhost"));
        return new Uri($"{uri.Scheme}://localhost:{uri.Port}/");
    }
}

public static partial class LabLogin
{
    // Signs in as a browser would: opens the sign-in page, takes the antiforgery token
    // from the form and posts username and password.
    public static async Task LoginAsync(HttpClient client, string username, string password, CancellationToken ct = default)
    {
        var page = await client.GetStringAsync("/login", ct);
        var token = AntiforgeryToken().Match(page);
        if (!token.Success)
            throw new InvalidOperationException("Antiforgery token not found on the sign-in page.");

        using var response = await client.PostAsync("/auth/login", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = WebUtility.HtmlDecode(token.Groups["v"].Value),
            ["Username"] = username,
            ["Password"] = password,
        }), ct);

        var location = response.Headers.Location?.OriginalString ?? "";
        if (response.StatusCode != HttpStatusCode.Redirect || location.Contains("error="))
            throw new InvalidOperationException($"Sign-in failed for user {username}.");
    }

    // The antiforgery token a Rampart form would include. Requests with a form need it
    // (for example a file upload), which ASP.NET Core accepts only with the token.
    public static async Task<string> GetAntiforgeryTokenAsync(HttpClient client, CancellationToken ct = default)
    {
        var page = await client.GetStringAsync("/login", ct);
        var token = AntiforgeryToken().Match(page);
        if (!token.Success)
            throw new InvalidOperationException("Antiforgery token not found.");
        return WebUtility.HtmlDecode(token.Groups["v"].Value);
    }

    [GeneratedRegex("""name="__RequestVerificationToken"[^>]*?value="(?<v>[^"]+)"|value="(?<v>[^"]+)"[^>]*?name="__RequestVerificationToken" """)]
    private static partial Regex AntiforgeryToken();
}
