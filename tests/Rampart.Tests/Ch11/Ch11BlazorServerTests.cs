using Rampart.Web.Lab;
using Microsoft.Extensions.DependencyInjection;

namespace Rampart.Tests.Ch11;

// Chapter 11 — Blazor Server specifics.
// For each case: on the vulnerable version the attack succeeds, on the secure one it is blocked.
public class Ch11BlazorServerTests(RampartFactory factory) : IClassFixture<RampartFactory>
{
    public static TheoryData<string> Cases => ["shared-singleton", "jsinvokable"];

    [Theory]
    [MemberData(nameof(Cases))]
    public async Task Vulnerable_version_lets_the_attack_through(string slug)
    {
        var run = await RunAsync(slug, CodeVariant.Vulnerable);

        Assert.True(run.Outcome == AttackOutcome.Succeeded, Describe(run));
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public async Task Secure_version_blocks_the_attack(string slug)
    {
        var run = await RunAsync(slug, CodeVariant.Secure);

        Assert.True(run.Outcome == AttackOutcome.Blocked, Describe(run));
    }

    private async Task<AttackRun> RunAsync(string slug, CodeVariant variant)
    {
        _ = factory.Server;
        using var scope = factory.Services.CreateScope();
        var labCase = scope.ServiceProvider.GetRequiredService<LabRegistry>().Find(11, slug)!;
        return await scope.ServiceProvider.GetRequiredService<LabCaseRunner>().RunAsync(labCase, variant);
    }

    // On failure the message shows the full log of the trial.
    private static string Describe(AttackRun run) =>
        $"Outcome {run.Outcome}: {run.Verdict}{Environment.NewLine}" + string.Join(Environment.NewLine, run.Steps.Select(s => s.Text));
}
