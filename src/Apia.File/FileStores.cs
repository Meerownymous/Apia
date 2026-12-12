using System.Collections.Concurrent;
using Apia.Identity;
using Apia.Indexes;
using Apia.Memory.Store;

namespace Apia.File;

/// <summary>
/// Stores in files under one directory, all staging their writes in the given change set, each reading by what the given
/// indexes name.
/// </summary>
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
}
