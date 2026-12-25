namespace Apia.Tests.Entities;

/// <summary>A film reel, whose minutes are a text and not a number.</summary>
public sealed record Reel(Guid MediumId, string Minutes) : Medium(MediumId);
