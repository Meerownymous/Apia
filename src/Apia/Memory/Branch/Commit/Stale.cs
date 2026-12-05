namespace Apia.Memory.Branch.Commit;

/// <summary>The outcome of a commit whose branch read entities that changed since, naming every stale read.</summary>
public sealed record Stale(IReadOnlyCollection<Changed> Changes);
