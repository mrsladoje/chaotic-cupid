using Shared.Dtos;

namespace Shared.Contracts;

/// <summary>
/// Spec interface #1 — the person-facing contract.
/// Operations a registered player can invoke.
/// </summary>
public interface IPersonService
{
    /// <summary>Register a player looking for a partner. Returns a validation result.</summary>
    RegistrationResult InitSinglePerson(PersonRegistration registration, string connectionId);

    /// <summary>
    /// Acknowledge the previously received letter, unlocking the caller for new ones. The caller is
    /// identified by their <paramref name="connectionId"/> (never trust a client-supplied username).
    /// </summary>
    void ConfirmReceipt(string connectionId);

    /// <summary>
    /// The caller (identified by <paramref name="connectionId"/>) blocks <paramref name="blockedUsername"/>
    /// so they stop receiving letters from that user.
    /// </summary>
    void BlockUser(string connectionId, string blockedUsername);

    /// <summary>Remove whichever player owns this connection (called on disconnect).</summary>
    void Disconnect(string connectionId);
}

/// <summary>Outcome of an <see cref="IPersonService.InitSinglePerson"/> call.</summary>
public sealed record RegistrationResult(bool Success, string Message);
