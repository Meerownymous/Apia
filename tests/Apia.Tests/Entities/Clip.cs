namespace Apia.Tests.Entities;

/// <summary>A medium with moving pictures.</summary>
public sealed record Clip(Guid MediumId) : Medium(MediumId);
