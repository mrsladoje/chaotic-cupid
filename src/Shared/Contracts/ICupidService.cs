namespace Shared.Contracts;

/// <summary>
/// Spec interface #2 — the cupid-facing contract.
/// Drives one matchmaking round: score every eligible pairing and push letters.
/// </summary>
public interface ICupidService
{
    /// <summary>Run a single send round (invoked once per minute by the background timer).</summary>
    Task SendLettersTickAsync(CancellationToken cancellationToken = default);
}
