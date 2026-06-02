namespace Shared.Dtos;

/// <summary>A love letter pushed from the cupid to a recipient.</summary>
public sealed record LetterDto(PersonInfo From, string Message);
