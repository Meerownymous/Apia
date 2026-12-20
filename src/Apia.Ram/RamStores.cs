using System.Collections.Concurrent;
using Apia.Identity;
using Apia.Indexes;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;

namespace Apia.Ram;

/// <summary>Stores in the process, which stage their writes in one change set and index what the indexes name.</summary>
public sealed class RamStores(IIdentities identities, IIndexes indexes, IWritingChangeSet changeSet) : IStores
{
    private readonly ConcurrentDictionary<Type, object> stores = new();

    /// <summary>Stores in the process without an index.</summary>
    public RamStores(IIdentities identities, IWritingChangeSet changeSet)
        : this(identities, new EmptyIndexes(), changeSet)
    {
    }

    public IStore<T> Store<T>() =>
        // The map keeps one object for each entity, and C# has no type that ties the key to the value.
#pragma warning disable STRICT1021
        (IStore<T>)stores.GetOrAdd(
            typeof(T),
            _ =>
                new RamStore<T>(
                    new IdVerifyingIdentity<T>(identities),
                    indexes.Of<T>(),
                    changeSet
                )
        );
#pragma warning restore STRICT1021
}
