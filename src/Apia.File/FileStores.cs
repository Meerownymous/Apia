using System.Collections.Concurrent;
using Apia.Identity;
using Apia.Memory.Store;

namespace Apia.File;

/// <summary>Stores in files under one directory, all staging their writes in the given change set.</summary>
public sealed class FileStores(
    string directory,
    IIdentities identities,
    IFileChangeSet changeSet,
    IGuard guard
)
    : IStores
{
    private readonly ConcurrentDictionary<Type, object> stores = new();

    public IStore<T> Store<T>() =>
        (IStore<T>)stores.GetOrAdd(
            typeof(T),
            _ =>
                new FileStore<T>(
                    new IdVerifyingIdentity<T>(identities),
                    changeSet,
                    guard,
                    new IndexedEntityFiles<T>(directory, new SystemTextEntityJson<T>())
                )
        );
}
