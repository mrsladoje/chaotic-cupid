using Server.Hubs;
using Server.Services;
using Server.State;
using Shared.Contracts;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSignalR();

// Shared in-memory state + the two spec "interfaces" + the per-minute cupid.
builder.Services.AddSingleton<PersonRegistry>();
builder.Services.AddSingleton<IPersonService, PersonService>();
builder.Services.AddSingleton<ICupidService, CupidService>();
builder.Services.AddHostedService<CupidBackgroundService>();

var app = builder.Build();

app.MapGet("/", () => "Haotični Kupidon server radi. SignalR hub: /cupid");
app.MapHub<CupidHub>("/cupid");

app.Run();

// Exposed so the integration tests can drive the app via WebApplicationFactory<Program>.
public partial class Program { }
