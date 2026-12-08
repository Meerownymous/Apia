using Apia.Memory.Store;
using Apia.Memory.Entities;

namespace Apia.Blobs;

/// <summary>A blob type that keeps its blobs as the one given.</summary>
public abstract class BlobTypeEnvelope<T> : IBlobType<T>
{
    private readonly IBlobType<T> inner;

    /// <summary>The blob type that keeps its blobs as the one given.</summary>
    public BlobTypeEnvelope(IBlobType<T> inner) => this.inner = inner;

    public IStore<T> Store(IStores stores, IContents contents, IStagedContents staged) =>
        inner.Store(stores, contents, staged);

    public IEntities<T> Entities(IEntitiesByType entities, IContents contents) => inner.Entities(entities, contents);

    public Task<T> Staged(T blob, IStagedContents staged) => inner.Staged(blob, staged);
}
