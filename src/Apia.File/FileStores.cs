using System.Collections.Concurrent;
using Apia;
using Apia.Identity;
using Apia.Memory.Store;

namespace Apia.File;

/// <summary>
/// The on-disk stores of one memory, one file per entity type, under one directory. Every one of them
/// writes into the memory's publication, which is what makes a commit over several types one step, and
/// reads from a file with an index at its head, which is what makes a read of one entity cost one entity.
/// </summary>
public sealed class FileStores(
    string directory,
    IIdentities identities,
    IPublication publication,
    IGuard guard)
    : IStores
{
    private readonly ConcurrentDictionary<Type, object> stores = new();

    public IStore<T> Store<T>()
        => (IStore<T>)stores.GetOrAdd(
            typeof(T),
            _ => new FileStore<T>(
                new GivenIdentity<T>(identities),
                publication,
                guard,
                new IndexedEntityFile<T>(directory, new EntityJson<T>())));
}
