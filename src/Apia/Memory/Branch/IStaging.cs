using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;
using Apia.Memory.Entities;

namespace Apia.Memory.Branch;

/// <summary>Staged saves and removals of one kind of entity, with the reads they depend on.</summary>
public interface IStaging<T>
{
    /// <summary>Stages the entity to be saved, replacing any earlier change to it.</summary>
    void Save(T entity);

    /// <summary>Stages the entity with this id to be removed, replacing any staged save.</summary>
    void Delete(Guid id);

    /// <summary>Entities of the store, with the staged changes applied.</summary>
    // A read by id notes the version it found, or that it found nothing.
    IEntities<T> Entities(IStore<T> store);

    /// <summary>Staged changes as a write into the store, which is refused if something read has changed since.</summary>
    IStagedChanges Changes(IStore<T> store);

    /// <summary>Copy of the staged saves and removals, without the reads.</summary>
    IStaging<T> Snapshot();
}
