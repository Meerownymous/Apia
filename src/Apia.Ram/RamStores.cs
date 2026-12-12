using System.Collections.Concurrent;
using Apia.Identity;
using Apia.Indexes;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;

namespace Apia.Ram;

/// <summary>Stores in the process, all staging their writes in the given change set, each indexing what the given indexes name.</summary>
public sealed class RamStores(IIdentities identities, IIndexes indexes, IWritingChangeSet changeSet) : IStores
{
    private readonly ConcurrentDictionary<Type, object> stores = new();

    /// <summary>Stores in the process without an index, all staging their writes in the given change set.</summary>
    public RamStores(IIdentities identities, IWritingChangeSet changeSet)
        : this(identities, new EmptyIndexes(), changeSet)
    {
    }

    public IStore<T> Store<T>() =>
        (IStore<T>)stores.GetOrAdd(
            typeof(T),
            _ =>
                new RamStore<T>(
                    new IdVerifyingIdentity<T>(identities),
                    indexes.Of<T>(),
                    changeSet
                )
        );
}
