namespace Apia.Tests.Entities;

public sealed record Clip(Guid MediumId) : Medium(MediumId);
