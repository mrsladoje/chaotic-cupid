using Server.Models;

namespace Server.State;

/// <summary>Immutable copy of a <see cref="Person"/> used for lock-free scoring inside the cupid tick.</summary>
public sealed record PersonSnapshot(
    string Username,
    string City,
    int Age,
    string Phone,
    string? ConnectionId,
    bool AwaitingConfirmation,
    IReadOnlySet<string> Blocked);

/// <summary>
/// Thread-safe in-memory store of registered players. All access is serialized through a single
/// lock — concurrency here is low (a handful of console clients plus one per-minute cupid tick),
/// so a coarse lock is both correct and simple.
/// </summary>
public sealed class PersonRegistry
{
    private readonly object _gate = new();
    private readonly Dictionary<string, Person> _people = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Register a new player, or update connection/details if the username already exists.</summary>
    public (bool added, Person person) Register(string username, string city, int age, string phone, string connectionId)
    {
        lock (_gate)
        {
            if (_people.TryGetValue(username, out var existing))
            {
                existing.City = city;
                existing.Age = age;
                existing.Phone = phone;
                existing.ConnectionId = connectionId;
                return (false, existing);
            }

            var person = new Person
            {
                Username = username,
                City = city,
                Age = age,
                Phone = phone,
                ConnectionId = connectionId
            };
            _people[username] = person;
            return (true, person);
        }
    }

    /// <summary>Clear the confirmation lock so the player can receive new letters again.</summary>
    public void Confirm(string username)
    {
        lock (_gate)
        {
            if (_people.TryGetValue(username, out var p))
                p.AwaitingConfirmation = false;
        }
    }

    /// <summary>Add <paramref name="blocked"/> to <paramref name="username"/>'s block list.</summary>
    public void Block(string username, string blocked)
    {
        lock (_gate)
        {
            if (_people.TryGetValue(username, out var p) &&
                !string.Equals(username, blocked, StringComparison.OrdinalIgnoreCase))
            {
                p.BlockedUsers.Add(blocked);
            }
        }
    }

    /// <summary>Resolve the username of whichever player currently owns <paramref name="connectionId"/>.</summary>
    public string? GetUsernameByConnection(string connectionId)
    {
        lock (_gate)
        {
            return _people.Values.FirstOrDefault(p => p.ConnectionId == connectionId)?.Username;
        }
    }

    /// <summary>Remove whichever player currently owns <paramref name="connectionId"/>.</summary>
    public void RemoveByConnection(string connectionId)
    {
        lock (_gate)
        {
            var key = _people.FirstOrDefault(kv => kv.Value.ConnectionId == connectionId).Key;
            if (key is not null)
                _people.Remove(key);
        }
    }

    /// <summary>Take an immutable snapshot of all players for lock-free scoring.</summary>
    public IReadOnlyList<PersonSnapshot> Snapshot()
    {
        lock (_gate)
        {
            return _people.Values
                .Select(p => new PersonSnapshot(
                    p.Username, p.City, p.Age, p.Phone, p.ConnectionId, p.AwaitingConfirmation,
                    new HashSet<string>(p.BlockedUsers, StringComparer.OrdinalIgnoreCase)))
                .ToList();
        }
    }

    /// <summary>
    /// Atomically reserve a player for a letter: if they exist, are connected, and are not already
    /// awaiting confirmation, set the lock and return their connection id; otherwise return null.
    /// This prevents two ticks (or a tick and a stale snapshot) from double-sending.
    /// </summary>
    public string? TryLockForLetter(string username)
    {
        lock (_gate)
        {
            if (_people.TryGetValue(username, out var p) &&
                p.ConnectionId is not null &&
                !p.AwaitingConfirmation)
            {
                p.AwaitingConfirmation = true;
                return p.ConnectionId;
            }
            return null;
        }
    }
}
