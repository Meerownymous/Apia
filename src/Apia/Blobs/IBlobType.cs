using Apia.Memory.Store;
using Apia.Memory.Entities;

namespace Apia.Blobs;

/// <summary>How a memory keeps the blobs of type T: their details in a store of their own, their raw data in its contents.</summary>
public interface IBlobType<T>
{
    /// <summary>The store of blobs of type T, keeping details in the given stores, reading raw data from the given contents and writing what the given branch staged.</summary>
    IStore<T> Store(IStores stores, IContents contents, IStagedContents staged);

    /// <summary>Read access to the blobs of type T, details through the given entities by type and raw data from the given contents.</summary>
    IEntities<T> Entities(IEntitiesByType entities, IContents contents);

    /// <summary>The given blob, its raw data staged by the given branch.</summary>
    Task<T> Staged(T blob, IStagedContents staged);
}
