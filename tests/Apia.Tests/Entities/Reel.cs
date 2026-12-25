namespace Apia.Tests.Entities;

/// <summary>Film reel whose minutes are a text, not a number.</summary>
public sealed record Reel(Guid MediumId, string Minutes) : Medium(MediumId);
