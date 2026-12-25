namespace Apia.Memory.Store;

/// <summary>What was read of one kind of entity: the version of each id found, and each id not found.</summary>
public sealed record Reads(IReadOnlyDictionary<Guid, Guid> Found, IReadOnlyCollection<Guid> Absent);
