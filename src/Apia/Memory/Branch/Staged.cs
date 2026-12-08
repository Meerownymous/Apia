namespace Apia.Memory.Branch;

/// <summary>
/// A branch's staged saves and removals for one type, the later call winning, and the ids it read: found at a
/// version or absent.
/// </summary>
public sealed record Staged<T>(
    IEntitiesById<T> Latest,
    HashSet<Guid> Removed,
    Dictionary<Guid, Guid> Read,
    HashSet<Guid> Absent
);
