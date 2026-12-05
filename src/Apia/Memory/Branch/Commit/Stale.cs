namespace Apia.Memory.Branch.Commit;

/// <summary>
/// The outcome of a commit whose branch read entities that changed since: nothing was written, and
/// <c>Changes</c> names every one.
/// </summary>
/// <remarks>
/// The use case decides what follows: run again from a new branch, which reads the new state and decides
/// afresh, or tell the caller what changed. Bound the retries. Racing commits that read one entity by id end as
/// one Committed and one Stale on every backend. Where Stale becomes frequent on a statistic, the writers share
/// an entity; model it as facts, one entity per event, and answer it with a projection. A rule that must hold
/// stays on the one entity all its writers read, and Stale is its protection.
/// </remarks>
public sealed record Stale(IReadOnlyCollection<Changed> Changes);
