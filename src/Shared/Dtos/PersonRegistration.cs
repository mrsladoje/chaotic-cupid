namespace Shared.Dtos;

/// <summary>Data a person submits when calling <c>InitSinglePerson</c>.</summary>
public sealed record PersonRegistration(string Username, string City, int Age, string Phone);
