namespace Apia.Memory.Branch.Commit;

/// <summary>An entity that changed, named by what it is and its id.</summary>
public sealed record Changed(Type EntityType, Guid Id);
