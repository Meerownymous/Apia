using OneOf;

namespace Apia.Memory.Branch.Commit;

/// <summary>Commits staged changes as one, all or nothing.</summary>
public interface ICommit
{
    /// <summary>
    /// Writes the staged changes when every read still holds, answering <see cref="Committed"/>; otherwise
    /// <see cref="Stale"/> naming every read that moved, with nothing written.
    /// </summary>
    Task<OneOf<Committed, Stale>> Write(IStagings staged);
}
