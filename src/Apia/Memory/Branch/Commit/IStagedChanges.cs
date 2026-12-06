using OneOf;

namespace Apia.Memory.Branch.Commit;

/// <summary>
/// The changes a branch staged, ready to be compared and written; a commit step asks for their outcome and
/// publishes the writing only when it is Committed.
/// </summary>
public interface IStagedChanges
{
    /// <summary>
    /// The entities read whose store answer has moved since, changed and newly arrived alike, each named once;
    /// empty when every read holds. Asking stages nothing.
    /// </summary>
    Task<IReadOnlyCollection<Changed>> StaleReads();

    /// <summary>
    /// These changes staged in the stores, asked against the reads in the same step: Committed when every read
    /// holds, Stale naming each moved read otherwise. An entity without an identifiable id throws before its
    /// type stages anything, and the commit step discards what a Stale or failed outcome staged.
    /// </summary>
    Task<OneOf<Committed, Stale>> Outcome();
}
