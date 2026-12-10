namespace Apia.Memory.Branch.Commit;

/// <summary>A version of one entity type, known by the type's id.</summary>
public sealed record TypeVersion(Guid Id, Guid Type, Guid Version);
