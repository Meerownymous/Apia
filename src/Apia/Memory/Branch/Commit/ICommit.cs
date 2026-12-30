using OneOf;

namespace Apia.Memory.Branch.Commit;

/// <summary>Commit that writes either all staged changes or none.</summary>
public interface ICommit
{
    /// <summary>
    /// Writes the staged changes, or writes nothing and returns <see cref="Stale"/> if something read has changed since.
    /// </summary>
    Task<OneOf<Committed, Stale>> Write(IStagings staged);
}
