using System.Net;
using Rampart.Web.Lab;
using Microsoft.Extensions.DependencyInjection;

namespace Rampart.Tests.Skeleton;

// Checks the hands-on trial flow with a fake case: chapter page without sign-in,
// "Start the trial", sign-in page with the instructions, "I did the trial".
public class ManualTrialTests
{
    private sealed class FakeTrialCase : LabCaseBase
    {
        public override int Chapter => 1;
        public override string Slug => "fake-trial";
        public override string Title => "Fake case with a hands-on trial";
        public override string Summary => "Used only by the skeleton tests.";
        public override string BookReference => "chapter 1, fake case";
        public override string Owasp => "—";
        public override string Iso27001 => "—";
        public override CodeLocation VulnerableCode => new("Ch00/Fake.cs", "vulnerable");
        public override CodeLocation SecureCode => new("Ch00/Fake.cs", "secure");
        public override string TestClass => nameof(ManualTrialTests);

        public override ManualTrial Trial => new(
            Username: "lumen",
            StartPath: "/portal",
            Vulnerable: Instructions("Fake vulnerable step with `/address/1`."),
            Secure: Instructions("Fake secure step."));

        private static TrialInstructions Instructions(string step) => new(
            [step], "Something happens.", "It proves something.",
            new BreakpointHint("Chapters/Ch00/Fake.cs", "on the STEP 1 line", ["`x` is 1"]));

        public override Task RunAsync(CodeVariant variant, AttackRun run, LabContext context, CancellationToken ct)
        {
            run.Blocked("not used");
            return Task.CompletedTask;
        }
    }

    private static RampartFactory CreateFactory() =>
        new() { ExtraServices = s => s.AddSingleton<ILabCase, FakeTrialCase>() };

    [Fact]
    public async Task Chapter_page_shows_the_two_boxes_without_login()
    {
        using var factory = CreateFactory();
        var client = factory.CreateBrowserClient();

        var response = await client.GetAsync("/lab/ch01");
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Start the trial on the vulnerable version", html);
        Assert.Contains("Start the trial on the secure version", html);
        Assert.Contains("Fake vulnerable step", html);
    }

    [Fact]
    public async Task Start_logs_out_remembers_the_trial_and_goes_to_login()
    {
        using var factory = CreateFactory();
        var client = await factory.CreateClientAsAsync("anna");

        var response = await StartAsync(client, CodeVariant.Vulnerable);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/login?returnUrl=%2Fportal", response.Headers.Location?.OriginalString);
        var cookies = string.Join(";", response.Headers.GetValues("Set-Cookie"));
        Assert.Contains($"{ActiveTrial.CookieName}=1%7Cfake-trial%7CVulnerable", cookies);

        // The sign-in page says who to sign in as and which version answers.
        var login = await client.GetStringAsync("/login?returnUrl=%2Fportal");
        Assert.Contains("vulnerable version", login);
        Assert.Contains("lumen", login);
    }

    [Fact]
    public async Task Start_rejects_a_case_without_manual_trial()
    {
        using var factory = CreateFactory();
        var client = factory.CreateBrowserClient();
        var token = await LabLogin.GetAntiforgeryTokenAsync(client);

        var response = await client.PostAsync("/lab/trial/start", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["Chapter"] = "1",
            ["CaseSlug"] = "idor-inesistente",
            ["Variant"] = "Vulnerable",
        }));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Done_returns_to_the_chapter_and_clears_the_trial()
    {
        using var factory = CreateFactory();
        var client = factory.CreateBrowserClient();
        await StartAsync(client, CodeVariant.Secure);
        var token = await LabLogin.GetAntiforgeryTokenAsync(client);

        var response = await client.PostAsync("/lab/trial/end", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["Done"] = "true",
        }));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/lab/ch01?tried=fake-trial&version=Secure", response.Headers.Location?.OriginalString);
        var cookies = string.Join(";", response.Headers.GetValues("Set-Cookie"));
        Assert.Contains($"{ActiveTrial.CookieName}=;", cookies);
    }

    [Fact]
    public void Only_the_case_on_trial_uses_the_vulnerable_code()
    {
        var state = new LabTrialState(new ActiveTrial(1, "idor", CodeVariant.Vulnerable));

        Assert.Equal(CodeVariant.Vulnerable, state.VariantFor(1, "idor"));
        Assert.Equal(CodeVariant.Secure, state.VariantFor(1, "function-level"));
        Assert.Equal(CodeVariant.Secure, state.VariantFor(2, "idor"));
        Assert.Equal(CodeVariant.Secure, new LabTrialState(null).VariantFor(1, "idor"));
    }

    private static async Task<HttpResponseMessage> StartAsync(HttpClient client, CodeVariant variant)
    {
        var token = await LabLogin.GetAntiforgeryTokenAsync(client);
        return await client.PostAsync("/lab/trial/start", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["Chapter"] = "1",
            ["CaseSlug"] = "fake-trial",
            ["Variant"] = variant.ToString(),
        }));
    }
}
