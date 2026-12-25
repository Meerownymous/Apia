using OneOf;

namespace Apia.Memory.Branch.Commit;

/// <summary>Writes staged changes, all or none.</summary>
public interface ICommit
{
    /// <summary>
    /// Writes the staged changes, or nothing and gives <see cref="Stale"/> if something read has changed since.
    /// </summary>
    Task<OneOf<Committed, Stale>> Write(IStagings staged);
}
