using OneOf;

namespace Apia.Memory.Branch.Commit;

/// <summary>
/// The step a branch commits through: the backend's own way to make comparison and write indivisible. A memory
/// takes the step of its medium, and decorators add turns and patience; a use case commits through <see
/// cref="Apia.Memory.Branch.IBranch"/>.
/// </summary>
public interface ICommitStep
{
    /// <summary>
    /// <see cref="Committed"/> when every read still holds and the write went through, or <see cref="Stale"/>
    /// naming every read that moved, with nothing written.
    /// </summary>
    Task<OneOf<Committed, Stale>> Outcome(IStagings staged);
}
