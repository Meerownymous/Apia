using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;
using Apia.Memory.Vault;

namespace Apia.Memory.Branch;

/// <summary>A staging that answers as the one given.</summary>
public abstract class StagingEnvelope<T> : IStaging<T>
{
    private readonly IStaging<T> inner;

    /// <summary>The staging that answers as the one given.</summary>
    public StagingEnvelope(IStaging<T> inner) => this.inner = inner;

    public void Save(T entity) => inner.Save(entity);

    public void Delete(Guid id) => inner.Delete(id);

    public IVault<T> Vault(IStore<T> store) => inner.Vault(store);

    public IStagedChanges Changes(IStore<T> store) => inner.Changes(store);
}
