namespace Apia.Memory.Branch.Commit;

/// <summary>A version of the entity type that has the given id among types.</summary>
public sealed record TypeVersion(Guid Id, Guid Type, Guid Version);
