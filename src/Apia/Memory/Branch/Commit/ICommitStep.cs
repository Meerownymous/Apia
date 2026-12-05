using OneOf;

namespace Apia.Memory.Branch.Commit;

/// <summary>The indivisible step of a commit, comparing what a branch read and writing its changes; one per backend.</summary>
public interface ICommitStep
{
    /// <summary>
    /// <see cref="Committed"/> when every read still holds and the write went through, or <see cref="Stale"/> naming
    /// every read that moved, with nothing written.
    /// </summary>
    Task<OneOf<Committed, Stale>> Outcome(IStagings staged);
}
