namespace Apia.Memory.Store;

/// <summary>
/// What a commit read of one entity type: each id found, at the version it was found at, and each id found absent.
/// </summary>
public sealed record Reads(IReadOnlyDictionary<Guid, Guid> Found, IReadOnlyCollection<Guid> Absent);
