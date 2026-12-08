namespace Apia.Memory.Branch.Commit;

/// <summary>
/// An entity written, named by its type and id: by the commit itself in a Committed outcome, by another branch since the
/// read in a Stale one.
/// </summary>
/// <remarks>
/// Read the entries of a Stale outcome to tell the caller what to refresh, or to load them again and run the
/// use case once more.
/// </remarks>
public sealed record Changed(Type EntityType, Guid Id);
