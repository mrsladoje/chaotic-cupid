using Microsoft.AspNetCore.SignalR;
using Shared.Contracts;
using Shared.Dtos;

namespace Server.Hubs;

/// <summary>
/// SignalR hub: the connection surface for console clients. Client-callable methods delegate to
/// <see cref="IPersonService"/>; the cupid pushes back via the "ReceiveLetter" client method.
/// </summary>
public sealed class CupidHub : Hub
{
    private readonly IPersonService _persons;

    public CupidHub(IPersonService persons) => _persons = persons;

    public RegistrationResult InitSinglePerson(PersonRegistration registration)
        => _persons.InitSinglePerson(registration, Context.ConnectionId);

    public void ConfirmReceipt() => _persons.ConfirmReceipt(Context.ConnectionId);

    public void BlockUser(string blockedUsername)
        => _persons.BlockUser(Context.ConnectionId, blockedUsername);

    public override Task OnDisconnectedAsync(Exception? exception)
    {
        _persons.Disconnect(Context.ConnectionId);
        return base.OnDisconnectedAsync(exception);
    }
}
