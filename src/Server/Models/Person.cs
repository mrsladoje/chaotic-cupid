namespace Server.Models;

/// <summary>Server-side mutable state for one registered player.</summary>
public sealed class Person
{
    public required string Username { get; init; }
    public string City { get; set; } = "";
    public int Age { get; set; }
    public string Phone { get; set; } = "";

    /// <summary>SignalR connection id used to push letters to this player.</summary>
    public string? ConnectionId { get; set; }

    /// <summary>True while the player owes a confirmation for the last letter (req. 5 lock).</summary>
    public bool AwaitingConfirmation { get; set; }

    /// <summary>Usernames this player has blocked — they receive no letters "from" these users.</summary>
    public HashSet<string> BlockedUsers { get; } = new(StringComparer.OrdinalIgnoreCase);
}
