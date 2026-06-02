using Server.State;
using Shared.Contracts;
using Shared.Dtos;

namespace Server.Services;

/// <summary>Implements the person-facing contract on top of <see cref="PersonRegistry"/>.</summary>
public sealed class PersonService : IPersonService
{
    private readonly PersonRegistry _registry;
    private readonly ILogger<PersonService> _logger;

    public PersonService(PersonRegistry registry, ILogger<PersonService> logger)
    {
        _registry = registry;
        _logger = logger;
    }

    public RegistrationResult InitSinglePerson(PersonRegistration r, string connectionId)
    {
        // Server-side guard. The client validates too, but never trust the wire.
        if (string.IsNullOrWhiteSpace(r.Username))
            return new RegistrationResult(false, "Username ne sme biti prazan.");
        if (string.IsNullOrWhiteSpace(r.City))
            return new RegistrationResult(false, "Grad ne sme biti prazan.");
        if (r.Age < 0)
            return new RegistrationResult(false, "Godine ne smeju biti negativne.");
        if (string.IsNullOrWhiteSpace(r.Phone) || !r.Phone.All(char.IsDigit))
            return new RegistrationResult(false, "Broj telefona mora sadržati samo cifre.");

        var (added, _) = _registry.Register(r.Username, r.City, r.Age, r.Phone, connectionId);
        _logger.LogInformation("{Action}: {User} ({City}, {Age})",
            added ? "Registered" : "Reconnected", r.Username, r.City, r.Age);

        return new RegistrationResult(true,
            added ? $"Dobrodošao/la, {r.Username}!" : $"Ponovo povezan: {r.Username}.");
    }

    public void ConfirmReceipt(string connectionId)
    {
        var username = _registry.GetUsernameByConnection(connectionId);
        if (username is null) return;
        _registry.Confirm(username);
        _logger.LogInformation("{User} potvrdio prijem.", username);
    }

    public void BlockUser(string connectionId, string blockedUsername)
    {
        var username = _registry.GetUsernameByConnection(connectionId);
        if (username is null) return;
        _registry.Block(username, blockedUsername);
        _logger.LogInformation("{User} blokirao {Blocked}.", username, blockedUsername);
    }

    public void Disconnect(string connectionId) => _registry.RemoveByConnection(connectionId);
}
