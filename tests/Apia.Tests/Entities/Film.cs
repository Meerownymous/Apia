namespace Apia.Tests.Entities;

/// <summary>Medium that lasts some minutes.</summary>
public sealed record Film(Guid MediumId, int Minutes) : Medium(MediumId);
