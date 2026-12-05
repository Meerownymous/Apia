namespace Apia.Memory.Branch.Commit;

/// <summary>An entity a branch read and another branch wrote since, named by its type and id.</summary>
public sealed record Changed(Type EntityType, Guid Id);
