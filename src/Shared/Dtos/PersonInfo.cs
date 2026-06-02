namespace Shared.Dtos;

/// <summary>
/// Sender details shown to the recipient when a letter arrives.
/// <see cref="Phone"/> is null when the attached message is the "not interested" tagline
/// (the phone number must not be printed in that case).
/// </summary>
public sealed record PersonInfo(string Username, string City, int Age, string? Phone);
