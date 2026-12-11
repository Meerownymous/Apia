namespace Apia.Tests.Entities;

/// <summary>A clip, a medium that moves.</summary>
public sealed record Clip(Guid MediumId) : Medium(MediumId);
