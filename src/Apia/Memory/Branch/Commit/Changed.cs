namespace Apia.Memory.Branch.Commit;

/// <summary>An entity that changed, named by its type and id.</summary>
public sealed record Changed(Type EntityType, Guid Id);
