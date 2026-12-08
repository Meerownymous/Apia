using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;
using Apia.Memory.Entities;

namespace Apia.Memory.Branch;

/// <summary>
/// What a branch staged and read of entities of type T, in one place: a use case's saves and deletes go in here,
/// the branch's reads of the type pass through it, and the commit takes its changes from it.
/// </summary>
public interface IStaging<T>
{
    /// <summary>Stages this entity to be saved, in place of whatever the branch staged under its id.</summary>
    void Save(T entity);

    /// <summary>Stages the entity under this id to be removed, in place of a save the branch staged under it.</summary>
    void Delete(Guid id);

    /// <summary>
    /// The entities of type T as the branch sees them, its staged changes over the given store; a read by id notes
    /// the version found or the absence, which the commit checks.
    /// </summary>
    IEntities<T> Entities(IStore<T> store);

    /// <summary>
    /// The staged changes of type T over the given store: the reads that have moved since, and the writing that
    /// stands on every read.
    /// </summary>
    IStagedChanges Changes(IStore<T> store);
}
