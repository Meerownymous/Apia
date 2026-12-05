namespace Apia.Memory.Branch.Commit;

/// <summary>
/// The outcome of a commit whose branch decided on reads that moved since: nothing was written, <c>Changes</c>
/// names every entity read by id that changed, and <c>Answers</c> every question whose answer differs now.
/// </summary>
/// <remarks>
/// The use case decides what follows: run again from a new branch, which reads the new state and decides
/// afresh, or tell the caller what changed. Apia never repeats a branch on its own; bound the retries. Racing
/// commits that read one entity by id, or that decided on one answer, end as one Committed and the rest Stale on
/// every backend. Where Stale becomes frequent on a statistic, the writers share an entity; model it as facts,
/// one entity per event, and answer it with a projection. A rule that must hold stays on the one entity all its
/// writers read, or on a question every writer asks, and Stale is its protection.
/// </remarks>
public sealed record Stale(IReadOnlyCollection<Changed> Changes, IReadOnlyCollection<ChangedAnswer> Answers)
{
    /// <summary>A stale outcome naming entities read by id alone.</summary>
    public Stale(IReadOnlyCollection<Changed> changes) : this(changes, Array.Empty<ChangedAnswer>())
    {
    }
}
