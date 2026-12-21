using Apia.Identity;
using Apia.Indexes;
using Apia.Kinds;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;

namespace Apia.Ram;

/// <summary>Stores in the process, which stage their writes in one change set and index what the indexes name.</summary>
public sealed class RamStores(IIdentities identities, IIndexes indexes, IWritingChangeSet changeSet) : IStores
{
    private readonly KeptKindValues stores = new();

    /// <summary>Stores in the process without an index.</summary>
    public RamStores(IIdentities identities, IWritingChangeSet changeSet)
        : this(identities, new EmptyIndexes(), changeSet)
    {
    }

    public IStore<T> Store<T>() =>
        stores.Value(
            (identities, indexes, changeSet),
            static parts =>
                new RamStore<T>(
                    new IdVerifyingIdentity<T>(parts.identities),
                    parts.indexes.Of<T>(),
                    parts.changeSet
                )
        );
}
