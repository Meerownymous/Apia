namespace Apia.Tests.Entities;

/// <summary>A photo, a medium that stands still.</summary>
public sealed record Photo(Guid MediumId) : Medium(MediumId);
