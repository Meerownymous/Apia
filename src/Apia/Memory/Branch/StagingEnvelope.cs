using Apia.Memory.Branch.Commit;
using Apia.Memory.Entities;
using Apia.Memory.Store;

namespace Apia.Memory.Branch;

/// <summary>A staging that answers as the given functions do.</summary>
public abstract class StagingEnvelope<T>(
    Action<T> save,
    Action<Guid> delete,
    Func<IStore<T>, IEntities<T>> storeAsEntities,
    Func<IStore<T>, IStagedChanges> storeAsChanges,
    Func<IStaging<T>> snapshot
)
    : IStaging<T>
{
    /// <summary>The staging that answers as the one given.</summary>
    public StagingEnvelope(IStaging<T> inner)
        : this(inner.Save, inner.Delete, inner.Entities, inner.Changes, inner.Snapshot)
    {
    }

    public void Save(T entity) => save(entity);

    public void Delete(Guid id) => delete(id);

    public IEntities<T> Entities(IStore<T> store) => storeAsEntities(store);

    public IStagedChanges Changes(IStore<T> store) => storeAsChanges(store);

    public IStaging<T> Snapshot() => snapshot();
}
