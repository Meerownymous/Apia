using Apia.Identity;
using Apia.Indexes;
using Apia.Sources;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;

namespace Apia.Ram;

/// <summary>Stores in this process that stage their writes in a change set.</summary>
public sealed class RamStores(IIdentities identities, IIndexes indexes, IWritingChangeSet changeSet) : IStores
{
    private readonly StickyObjectSource stores = new();

    /// <summary>Stores without indexes.</summary>
    public RamStores(IIdentities identities, IWritingChangeSet changeSet)
        : this(identities, new EmptyIndexes(), changeSet)
    {
    }

    public IStore<T> Store<T>() =>
        stores.Object(
            (identities, indexes, changeSet),
            static parts =>
                new RamStore<T>(
                    new IdVerifyingIdentity<T>(parts.identities),
                    parts.indexes.Of<T>(),
                    parts.changeSet
                )
        );
}
