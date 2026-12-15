namespace Apia.Memory.Store;

/// <summary>What was read of one entity: each id found, at its version, and each id found absent.</summary>
public sealed record Reads(IReadOnlyDictionary<Guid, Guid> Found, IReadOnlyCollection<Guid> Absent);
