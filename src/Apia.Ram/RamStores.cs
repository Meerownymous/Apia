using System.Collections.Concurrent;
using Apia.Identity;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;

namespace Apia.Ram;

/// <summary>Stores in the process, all staging their writes among the given writings.</summary>
public sealed class RamStores(IIdentities identities, IStagedWritings writings) : IStores
{
    private readonly ConcurrentDictionary<Type, object> stores = new();

    public IStore<T> Store<T>() =>
        (IStore<T>)stores.GetOrAdd(
            typeof(T),
            _ =>
                new RamStore<T>(
                    new IdVerifyingIdentity<T>(identities),
                    writings
                )
        );
}
