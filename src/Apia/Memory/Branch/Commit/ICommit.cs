using OneOf;

namespace Apia.Memory.Branch.Commit;

/// <summary>The step that writes staged changes, all of them or none.</summary>
public interface ICommit
{
    /// <summary>
    /// Writes the staged changes, or writes nothing and gives <see cref="Stale"/> if something read has changed since.
    /// </summary>
    Task<OneOf<Committed, Stale>> Write(IStagings staged);
}
