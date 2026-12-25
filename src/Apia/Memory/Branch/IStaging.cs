using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;
using Apia.Memory.Entities;

namespace Apia.Memory.Branch;

/// <summary>The staged saves and removals of one kind of entity, with the reads they depend on.</summary>
public interface IStaging<T>
{
    /// <summary>Stages the entity to be saved, in place of an earlier change to it.</summary>
    void Save(T entity);

    /// <summary>Stages the entity with this id to be removed, in place of a save staged for it.</summary>
    void Delete(Guid id);

    /// <summary>The entities of the given store, with the staged changes applied.</summary>
    // A read by id notes the version it found, or that it found nothing.
    IEntities<T> Entities(IStore<T> store);

    /// <summary>
    /// The staged changes as a write into the given store, refused if something read has changed since.
    /// </summary>
    IStagedChanges Changes(IStore<T> store);

    /// <summary>A copy of the staged saves and removals, without the reads.</summary>
    IStaging<T> Snapshot();
}
