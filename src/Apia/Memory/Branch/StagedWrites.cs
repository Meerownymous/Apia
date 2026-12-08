namespace Apia.Memory.Branch;

/// <summary>The saves a branch staged for one type, one entity per id, and the ids it staged to be removed.</summary>
public sealed record StagedWrites<T>(IReadOnlyDictionary<Guid, T> Saved, IReadOnlySet<Guid> Removed);
