namespace Apia.Tests.Entities;

/// <summary>A film, a medium that lasts some minutes.</summary>
public sealed record Film(Guid MediumId, int Minutes) : Medium(MediumId);
