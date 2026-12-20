using System.Collections.Concurrent;
using Apia.Identity;
using Apia.Indexes;
using Apia.Memory.Store;

namespace Apia.File;

/// <summary>Stores in files under one directory, which all stage their writes in the given change set.</summary>
public sealed class FileStores(
    string directory,
    IIdentities identities,
    IIndexes indexes,
    IFileChangeSet changeSet,
    IGuard guard
)
    : IStores
{
    private readonly ConcurrentDictionary<Type, object> stores = new();

    public IStore<T> Store<T>() =>
        // The map keeps one object for each entity, and C# has no type that ties the key to the value.
#pragma warning disable STRICT1021
        (IStore<T>)stores.GetOrAdd(
            typeof(T),
            _ =>
                new FileStore<T>(
                    new IdVerifyingIdentity<T>(identities),
                    indexes.Of<T>(),
                    changeSet,
                    guard,
                    new IndexedEntityFiles<T>(directory, new SystemTextEntityJson<T>())
                )
        );
#pragma warning restore STRICT1021
}
