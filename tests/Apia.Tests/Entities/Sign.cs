namespace Apia.Tests.Entities;

/// <summary>A sign with one letter, and its meaning in several languages.</summary>
public sealed record Sign(Guid SignId, char Letter, IReadOnlyDictionary<string, string> Meanings);
