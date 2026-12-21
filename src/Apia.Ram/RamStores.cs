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

    public IStore<T> Store<T>() => stores.Value(this, static ramStores => ramStores.RamStore<T>());

    /// <summary>The store of one entity in the process.</summary>
    private IStore<T> RamStore<T>() =>
        new RamStore<T>(
            new IdVerifyingIdentity<T>(identities),
            indexes.Of<T>(),
            changeSet
        );
}
