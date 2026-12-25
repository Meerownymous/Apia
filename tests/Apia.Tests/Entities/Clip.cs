namespace Apia.Tests.Entities;

/// <summary>Medium with moving pictures.</summary>
public sealed record Clip(Guid MediumId) : Medium(MediumId);
