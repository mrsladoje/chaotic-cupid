using Microsoft.AspNetCore.SignalR.Client;
using Shared;
using Shared.Contracts;
using Shared.Dtos;

const string serverUrl = "http://localhost:5215/cupid";

Console.OutputEncoding = System.Text.Encoding.UTF8;
Console.WriteLine("=== Haotični Kupidon — klijent ===");
Console.WriteLine();

// 1. Registration input with validation (req. 1).
var username = ReadNonEmpty("Username: ");
var city = ReadNonEmpty("Grad: ");
var age = ReadNonNegativeInt("Godine: ");
var phone = ReadDigits("Broj telefona: ");
var registration = new PersonRegistration(username, city, age, phone);

var connection = new HubConnectionBuilder()
    .WithUrl(serverUrl)
    .WithAutomaticReconnect()
    .Build();

var sync = new object();
var awaitingConfirmation = false;

// If SignalR transparently reconnects, the server has dropped our registration (it removes a
// person on disconnect) — so re-register to keep receiving letters.
connection.Reconnected += async _ =>
{
    try { await connection.InvokeAsync<RegistrationResult>(ServerMethods.InitSinglePerson, registration); }
    catch { /* will retry on the next reconnect */ }
};

// Letters pushed by the cupid (req. 4).
connection.On<LetterDto>(ClientMethods.ReceiveLetter, letter =>
{
    lock (sync) awaitingConfirmation = true;

    Console.WriteLine();
    Console.WriteLine("💌  Stiglo ti je ljubavno pismo!");
    Console.WriteLine($"    Od:     {letter.From.Username}");
    Console.WriteLine($"    Grad:   {letter.From.City}");
    Console.WriteLine($"    Godine: {letter.From.Age}");
    if (letter.From.Phone is not null)
        Console.WriteLine($"    Telefon: {letter.From.Phone}");
    Console.WriteLine($"    Poruka: \"{letter.Message}\"");
    Console.WriteLine("    → Ukucaj 'confirm' da potvrdiš prijem (do tada ne primaš nova pisma).");
    Console.Write("> ");
});

try
{
    await connection.StartAsync();
}
catch (Exception ex)
{
    Console.WriteLine($"❌ Ne mogu da se povežem na server ({serverUrl}): {ex.Message}");
    return;
}

var result = await connection.InvokeAsync<RegistrationResult>(ServerMethods.InitSinglePerson, registration);
Console.WriteLine(result.Success ? $"✅ {result.Message}" : $"❌ {result.Message}");
if (!result.Success)
{
    await connection.DisposeAsync();
    return;
}

Console.WriteLine();
Console.WriteLine("Komande:  'confirm'  |  '/block <username>'  |  '/quit'");
Console.Write("> ");

// 2. Console command loop (confirm / block / quit).
while (true)
{
    var line = Console.ReadLine();
    if (line is null) break;
    line = line.Trim();

    if (line.Length == 0 || line.Equals("confirm", StringComparison.OrdinalIgnoreCase))
    {
        bool wasAwaiting;
        lock (sync)
        {
            wasAwaiting = awaitingConfirmation;
            awaitingConfirmation = false;
        }

        if (wasAwaiting)
        {
            await connection.InvokeAsync(ServerMethods.ConfirmReceipt);
            Console.WriteLine("✅ Potvrđeno. Ponovo primaš pisma.");
        }
        else
        {
            Console.WriteLine("(Nema pisma za potvrdu.)");
        }
    }
    else if (line.StartsWith("/block ", StringComparison.OrdinalIgnoreCase))
    {
        var target = line[7..].Trim();
        if (target.Length == 0)
        {
            Console.WriteLine("Upotreba: /block <username>");
        }
        else
        {
            await connection.InvokeAsync(ServerMethods.BlockUser, target);
            Console.WriteLine($"🚫 Blokiran: {target}");
        }
    }
    else if (line.Equals("/quit", StringComparison.OrdinalIgnoreCase))
    {
        break;
    }
    else
    {
        Console.WriteLine("Nepoznata komanda. Koristi: 'confirm' | '/block <username>' | '/quit'");
    }

    Console.Write("> ");
}

await connection.DisposeAsync();

// --- input helpers (req. 1 validation messages) ---

static string ReadNonEmpty(string prompt)
{
    while (true)
    {
        Console.Write(prompt);
        var s = ReadLineOrExit();
        if (!string.IsNullOrWhiteSpace(s)) return s.Trim();
        Console.WriteLine("  ⚠️  Polje ne sme biti prazno. Pokušaj ponovo.");
    }
}

static int ReadNonNegativeInt(string prompt)
{
    while (true)
    {
        Console.Write(prompt);
        var s = ReadLineOrExit();
        if (string.IsNullOrWhiteSpace(s))
        {
            Console.WriteLine("  ⚠️  Polje ne sme biti prazno.");
            continue;
        }
        s = s.Trim();
        if (!int.TryParse(s, out var n))
        {
            Console.WriteLine("  ⚠️  Mora biti ceo broj (ne slova/karakteri).");
            continue;
        }
        if (n < 0)
        {
            Console.WriteLine("  ⚠️  Broj ne sme biti negativan.");
            continue;
        }
        return n;
    }
}

static string ReadDigits(string prompt)
{
    while (true)
    {
        Console.Write(prompt);
        var s = ReadLineOrExit();
        if (string.IsNullOrWhiteSpace(s))
        {
            Console.WriteLine("  ⚠️  Polje ne sme biti prazno.");
            continue;
        }
        s = s.Trim();
        if (!s.All(char.IsDigit))
        {
            Console.WriteLine("  ⚠️  Telefon sme sadržati samo cifre (bez slova/znakova/negativnih brojeva).");
            continue;
        }
        return s;
    }
}

// Reads a line; if the input stream is closed (EOF / Ctrl-D) the client exits cleanly
// instead of spinning in a validation loop on repeated null reads.
static string? ReadLineOrExit()
{
    var line = Console.ReadLine();
    if (line is null)
    {
        Console.WriteLine();
        Console.WriteLine("(Kraj unosa — izlazim.)");
        Environment.Exit(0);
    }
    return line;
}
