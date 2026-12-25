namespace Apia.Memory.Store;

/// <summary>Reads of one kind of entity: version of each id found, and each id not found.</summary>
public sealed record Reads(IReadOnlyDictionary<Guid, Guid> Found, IReadOnlyCollection<Guid> Absent);
