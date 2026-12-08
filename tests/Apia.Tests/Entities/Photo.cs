namespace Apia.Tests.Entities;

public sealed record Photo(Guid MediumId) : Medium(MediumId);
