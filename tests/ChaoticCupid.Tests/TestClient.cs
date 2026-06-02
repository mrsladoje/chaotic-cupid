using System.Threading.Channels;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.SignalR.Client;
using Shared;
using Shared.Contracts;
using Shared.Dtos;

namespace ChaoticCupid.Tests;

/// <summary>
/// A real SignalR client connected to the in-memory test server (long-polling over the TestServer
/// handler). Captures pushed letters into a channel so tests can await them with a timeout.
/// </summary>
internal sealed class TestClient : IAsyncDisposable
{
    private readonly HubConnection _connection;
    private readonly Channel<LetterDto> _letters = Channel.CreateUnbounded<LetterDto>();

    public string Username { get; }

    private TestClient(HubConnection connection, string username)
    {
        _connection = connection;
        Username = username;
        _connection.On<LetterDto>(ClientMethods.ReceiveLetter, letter => _letters.Writer.TryWrite(letter));
    }

    /// <summary>Connect a client to the test server (does not register yet).</summary>
    public static async Task<TestClient> ConnectAsync(WebApplicationFactory<Program> factory, string username)
    {
        var connection = new HubConnectionBuilder()
            .WithUrl(new Uri(factory.Server.BaseAddress, "cupid"), options =>
            {
                options.Transports = HttpTransportType.LongPolling;
                options.HttpMessageHandlerFactory = _ => factory.Server.CreateHandler();
            })
            .Build();

        var client = new TestClient(connection, username);
        await connection.StartAsync();
        return client;
    }

    public Task<RegistrationResult> RegisterAsync(PersonRegistration registration) =>
        _connection.InvokeAsync<RegistrationResult>(ServerMethods.InitSinglePerson, registration);

    public Task ConfirmAsync() => _connection.InvokeAsync(ServerMethods.ConfirmReceipt);

    public Task BlockAsync(string blockedUsername) => _connection.InvokeAsync(ServerMethods.BlockUser, blockedUsername);

    /// <summary>Returns the next pushed letter, or null if none arrives within <paramref name="timeout"/>.</summary>
    public async Task<LetterDto?> WaitForLetterAsync(TimeSpan timeout)
    {
        using var cts = new CancellationTokenSource(timeout);
        try
        {
            return await _letters.Reader.ReadAsync(cts.Token);
        }
        catch (OperationCanceledException)
        {
            return null;
        }
    }

    public async ValueTask DisposeAsync() => await _connection.DisposeAsync();
}
