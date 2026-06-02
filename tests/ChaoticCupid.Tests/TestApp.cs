using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Shared.Contracts;

namespace ChaoticCupid.Tests;

/// <summary>Helpers for spinning up the real server in-memory and driving the cupid deterministically.</summary>
internal static class TestApp
{
    /// <summary>
    /// A fresh in-memory host per test (so the in-memory registry is isolated). The cupid's timer
    /// interval is set absurdly high so the background timer never fires during a test — instead
    /// tests trigger rounds explicitly via <see cref="TriggerCupidAsync"/>.
    /// </summary>
    public static WebApplicationFactory<Program> Create() =>
        new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder => builder.UseSetting("Cupid:IntervalSeconds", "100000"));

    /// <summary>Run exactly one matchmaking round, deterministically (no waiting on the timer).</summary>
    public static Task TriggerCupidAsync(WebApplicationFactory<Program> factory) =>
        factory.Services.GetRequiredService<ICupidService>().SendLettersTickAsync();
}
