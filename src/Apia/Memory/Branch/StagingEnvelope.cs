using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;
using Apia.Memory.Entities;

namespace Apia.Memory.Branch;

/// <summary>A staging that answers as the one given.</summary>
public abstract class StagingEnvelope<T>(IStaging<T> inner) : IStaging<T>
{
    public void Save(T entity) => inner.Save(entity);

    public void Delete(Guid id) => inner.Delete(id);

    public IEntities<T> Entities(IStore<T> store) => inner.Entities(store);

    public IStagedChanges Changes(IStore<T> store) => inner.Changes(store);

    public IStaging<T> Snapshot() => inner.Snapshot();
}
