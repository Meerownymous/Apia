using System.Collections.Concurrent;
using Apia.Identity;
using Apia.Memory.Store;

namespace Apia.File;

/// <summary>The on-disk stores of one memory under one directory, all publishing through one publication.</summary>
public sealed class FileStores(
    string directory,
    IIdentities identities,
    IPublication publication,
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
                    new GivenIdentity<T>(identities),
                    publication,
                    guard,
                    new IndexedEntityFile<T>(directory, new EntityJson<T>())
                )
        );
}
