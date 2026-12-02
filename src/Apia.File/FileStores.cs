using System.Collections.Concurrent;
using Apia;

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
    ITurn turn)
    : IStores
{
    private readonly ConcurrentDictionary<Type, object> stores = new();

    public IEntityStore<T> Store<T>() where T : notnull
        => (IEntityStore<T>)stores.GetOrAdd(
            typeof(T),
            _ => new FileEntityStore<T>(
                new GivenIdentity<T>(identities),
                publication,
                turn,
                new IndexedEntityFile<T>(directory, new EntityJson<T>())));
}
