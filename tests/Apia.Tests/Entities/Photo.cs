namespace Apia.Tests.Entities;

/// <summary>A medium with one still picture.</summary>
public sealed record Photo(Guid MediumId) : Medium(MediumId);
