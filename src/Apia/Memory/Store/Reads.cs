namespace Apia.Memory.Store;

/// <summary>Reads of one kind of entity, with the version of each id found and every id not found.</summary>
public sealed record Reads(IReadOnlyDictionary<Guid, Guid> Found, IReadOnlyCollection<Guid> Absent);
