using System.Collections.Concurrent;
using Apia.Identity;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;

namespace Apia.Ram;

/// <summary>Stores in the process, all staging their writes in the given change set.</summary>
public sealed class RamStores(IIdentities identities, IWritingChangeSet changeSet) : IStores
{
    private readonly ConcurrentDictionary<Type, object> stores = new();

    public IStore<T> Store<T>() =>
        (IStore<T>)stores.GetOrAdd(
            typeof(T),
            _ =>
                new RamStore<T>(
                    new IdVerifyingIdentity<T>(identities),
                    changeSet
                )
        );
}
