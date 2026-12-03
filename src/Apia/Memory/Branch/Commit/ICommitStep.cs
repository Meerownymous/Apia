using OneOf;

namespace Apia.Memory.Branch.Commit;

/// <summary>
/// The one step of a commit: what the branch read is compared against the stores, and the branch's
/// staged changes are written, with nothing able to come between the two. Two commits racing for the
/// same entity therefore end as one <see cref="Committed"/> and one <see cref="Stale"/>.
/// <para>
/// One per backend, because what makes the step indivisible is the medium's own: an in-process turn
/// where one process holds every commit, a serializable transaction where a database arbitrates.
/// </para>
/// </summary>
public interface ICommitStep
{
    /// <summary>
    /// <see cref="Committed"/> when nothing the branch read had moved and the write went through, or
    /// <see cref="Stale"/> naming every read that no longer held, in which case nothing is written.
    /// The step chooses the stores the staged changes are compared and written against.
    /// </summary>
    Task<OneOf<Committed, Stale>> Outcome(IStagings staged);
}
