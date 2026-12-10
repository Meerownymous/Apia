using System.Collections.Concurrent;
using Apia.Memory.Store;

namespace Apia.Memory.Branch.Revisions;

/// <summary>
/// The given stores, noting every revision of the entities they read, as read in the given stagings.
/// </summary>
public sealed class RevisionNotingStores(IStores inner, IStagings stagings) : IStores
{
    private readonly ConcurrentDictionary<Type, object> notingStores = new();

    public IStore<T> Store<T>() =>
        (IStore<T>)notingStores.GetOrAdd(typeof(T), static (_, stores) => stores.NotingStore<T>(), this);

    private IStore<T> NotingStore<T>() =>
        new RevisionNotingStore<T>(
            inner.Store<T>(),
            inner.Store<Revision<T>>(),
            stagings.Staging<Revision<T>>()
        );
}
