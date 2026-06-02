using Server.Hubs;
using Server.State;
using Microsoft.AspNetCore.SignalR;
using Shared;
using Shared.Contracts;
using Shared.Dtos;

namespace Server.Services;

/// <summary>
/// The matchmaking core. Each tick, for every eligible (unlocked, connected) recipient it scores
/// all candidate partners and pushes a letter "from" the highest-scoring one.
/// </summary>
public sealed class CupidService : ICupidService
{
    private readonly PersonRegistry _registry;
    private readonly IHubContext<CupidHub> _hub;
    private readonly ILogger<CupidService> _logger;

    private static readonly string[] Messages =
    {
        "Radujem se našem susretu!",
        "Želim da se upoznamo.",
        NotInterested
    };

    private const string NotInterested = "Nisam zainteresovan/a za upoznavanje.";

    public CupidService(PersonRegistry registry, IHubContext<CupidHub> hub, ILogger<CupidService> logger)
    {
        _registry = registry;
        _hub = hub;
        _logger = logger;
    }

    public async Task SendLettersTickAsync(CancellationToken ct = default)
    {
        var people = _registry.Snapshot();

        foreach (var recipient in people)
        {
            // Req. 5: locked players (awaiting confirmation) and offline players are skipped.
            if (recipient.AwaitingConfirmation || recipient.ConnectionId is null)
                continue;

            // Candidates: everyone except self and anyone this recipient has blocked (req. 2 + 6).
            var best = people
                .Where(c => !string.Equals(c.Username, recipient.Username, StringComparison.OrdinalIgnoreCase))
                .Where(c => !recipient.Blocked.Contains(c.Username))
                .Select(c => (cand: c, score: Score(recipient, c)))
                .OrderByDescending(x => x.score)
                .FirstOrDefault();

            if (best.cand is null)
                continue; // no one to match with

            // Atomically re-check and lock the recipient before sending (guards against races).
            var connectionId = _registry.TryLockForLetter(recipient.Username);
            if (connectionId is null)
                continue;

            var message = Messages[CryptoRandom.Next(0, Messages.Length - 1)];

            // Req. 4: for the "not interested" tagline the phone number is omitted.
            var phone = message == NotInterested ? null : best.cand.Phone;
            var from = new PersonInfo(best.cand.Username, best.cand.City, best.cand.Age, phone);
            var letter = new LetterDto(from, message);

            await _hub.Clients.Client(connectionId).SendAsync(ClientMethods.ReceiveLetter, letter, ct);
            _logger.LogInformation("💌 {From} -> {To} (\"{Msg}\")",
                best.cand.Username, recipient.Username, message);
        }
    }

    /// <summary>
    /// Spec scoring (req. 3): the deterministic part (same city +30, age within ±2 years +20) plus
    /// a cryptographic random factor of 0..100 from <see cref="CryptoRandom"/>.
    /// </summary>
    private static int Score(PersonSnapshot recipient, PersonSnapshot candidate)
        => BaseScore(recipient, candidate) + CryptoRandom.Next(0, 100); // + nasumični faktor 0..100

    /// <summary>Deterministic match score (no randomness) — split out so it can be unit-tested.</summary>
    internal static int BaseScore(PersonSnapshot recipient, PersonSnapshot candidate)
    {
        var score = 0;
        if (string.Equals(recipient.City, candidate.City, StringComparison.OrdinalIgnoreCase))
            score += 30;
        if (Math.Abs(recipient.Age - candidate.Age) <= 2)
            score += 20;
        return score;
    }
}
