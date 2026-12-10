using System.Collections.Concurrent;
using Apia.Memory.Store;

namespace Apia.Memory.Branch.Revisions;

/// <summary>
/// The given stores, noting every revision of each entity type they read, as read in the given stagings.
/// </summary>
public sealed class RevisionNotingStores(IStores inner, IStagings noted) : IStores
{
    private readonly ConcurrentDictionary<Type, object> opened = new();

    public IStore<T> Store<T>() =>
        (IStore<T>)opened.GetOrAdd(typeof(T), static (_, stores) => stores.NotingStore<T>(), this);

    private IStore<T> NotingStore<T>() =>
        new RevisionNotingStore<T>(
            inner.Store<T>(),
            inner.Store<Revision<T>>(),
            noted.Staging<Revision<T>>()
        );
}
