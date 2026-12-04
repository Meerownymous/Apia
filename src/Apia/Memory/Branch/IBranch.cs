using Apia.Memory.Branch.Commit;
using OneOf;

namespace Apia.Memory.Branch;

/// <summary>
/// A unit of work, and the only way to write. Changes staged on it reach the stores only on commit.
/// <para>
/// A use case that writes reads through <see cref="Recall"/> and has no other read, so this branch's
/// commit can protect every decision it took. Answering <see cref="Stale"/> belongs to the use case:
/// it decides again in its own terms, because Apia never repeats a branch on its own.
/// </para>
/// </summary>
public interface IBranch
{
    /// <summary>
    /// What this branch gives back: its staged changes layered over the committed state, so that a
    /// write followed by a read inside one unit of work returns what was written. It opens no further
    /// unit of work.
    /// </summary>
    IRecall Recall();

    /// <summary>Stages the given entity, replacing any staged or stored entity with the same id.</summary>
    Task Save<T>(T entity);

    /// <summary>Stages the removal of the entity of type T with the given id.</summary>
    Task Delete<T>(Guid id);

    /// <summary>
    /// Writes every staged change, or reports <see cref="Stale"/> naming every entity this branch read
    /// by id that changed since it was read, in which case nothing is written. Expected once per branch.
    /// </summary>
    Task<OneOf<Committed, Stale>> Commit();
}
