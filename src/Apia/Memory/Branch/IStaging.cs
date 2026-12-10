using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;
using Apia.Memory.Entities;

namespace Apia.Memory.Branch;

/// <summary>Saves and removals of entities of type T, staged, and the reads they rest on.</summary>
public interface IStaging<T>
{
    /// <summary>Stages this entity to be saved, in place of whatever is staged under its id.</summary>
    void Save(T entity);

    /// <summary>Stages the entity under this id to be removed, in place of a save staged under it.</summary>
    void Delete(Guid id);

    /// <summary>
    /// The entities of the given store with what is staged over them; a read by id notes the version found, or the
    /// absence.
    /// </summary>
    IEntities<T> Entities(IStore<T> store);

    /// <summary>What is staged, as a write into the given store that rests on every read noted.</summary>
    IStagedChanges Changes(IStore<T> store);

    /// <summary>The saves and removals as they stand now, in a staging of their own that rests on no read.</summary>
    IStaging<T> Snapshot();
}
