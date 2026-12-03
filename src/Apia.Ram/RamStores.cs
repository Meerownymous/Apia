using System.Collections.Concurrent;
using Apia;
using Apia.Identity;
using Apia.Memory.Store;

namespace Apia.Ram;

/// <summary>The in-memory stores of one memory, one per entity type, created when a type is first touched.</summary>
public sealed class RamStores(IIdentities identities) : IStores
{
    private readonly ConcurrentDictionary<Type, object> stores = new();

    public IStore<T> Store<T>()
        => (IStore<T>)stores.GetOrAdd(typeof(T), _ => new RamStore<T>(new GivenIdentity<T>(identities)));
}
