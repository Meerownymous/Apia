using OneOf;

namespace Apia.Memory.Branch.Commit;

/// <summary>Commits staged changes as one, all or nothing.</summary>
public interface ICommit
{
    /// <summary>
    /// <see cref="Committed"/> when every read still holds and the staged changes are written, or <see cref="Stale"/>
    /// naming every read that moved and every question answered differently now, with nothing written.
    /// </summary>
    Task<OneOf<Committed, Stale>> Outcome(IStagings staged);
}
