namespace Apia.Tests.Entities;

/// <summary>A reel of film, a medium that has its minutes written on its box.</summary>
public sealed record Reel(Guid MediumId, string Minutes) : Medium(MediumId);
