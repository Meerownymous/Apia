namespace Apia.Tests.Entities;

/// <summary>A sign: the letter on it, and what it says in each language.</summary>
public sealed record Sign(Guid SignId, char Letter, IReadOnlyDictionary<string, string> Meanings);
