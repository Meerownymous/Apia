namespace Apia.Tests.Entities;

/// <summary>Medium with one still picture.</summary>
public sealed record Photo(Guid MediumId) : Medium(MediumId);
