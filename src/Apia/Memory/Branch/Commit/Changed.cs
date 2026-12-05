namespace Apia.Memory.Branch.Commit;

/// <summary>An entity a branch read and another branch wrote since, named by its type and id.</summary>
/// <remarks>
/// Read the entries of a Stale outcome to tell the caller what to refresh, or to load them again and run the
/// use case once more.
/// </remarks>
public sealed record Changed(Type EntityType, Guid Id);
