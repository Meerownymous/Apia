using Apia.Identity;
using Apia.Memory.Blobs;
using Apia.Memory.Blueprint;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Branch;
using Apia.Memory.Entities;
using Apia.Memory.Store;
using Apia.Memory;
using Apia.Query;

namespace Apia.Ram;

/// <summary>A memory in the process, keeping entities as the very instances saved, and checking that queries are deterministic.</summary>
/// <remarks>
/// The first query of each kind is asked twice, answered by a warp or not, and a query whose answers differ throws an
/// InvalidOperationException naming it. A query is of the kind it prints as, so queries that print alike are of one
/// kind, and a kind whose query threw is new again. Commits run one at a time, and a read sees the state before or after
/// a commit; the two asks of a query see the same state. Entities the change staging stores hold are kept there. Blobs
/// are kept where a given blueprint names a <see cref="BlobFeature"/>.
/// </remarks>
public sealed class RamMemory(IWarps warps, IChangeStagingStores<IWritingChangeSet> changeStagingStores, params IBlueprint[] blueprints)
    : MemoryEnvelope(() =>
        ImprintedStoreMemory(
            warps,
            changeStagingStores,
            blueprints,
            new TurnReusingGuard(
                new ProcessGuard(
                    new SemaphoreSlim(1, 1)
                )
            ),
            new RamQueryKinds()
        )
    )
{
    /// <summary>A memory of the blueprints, whose queries all answer by their own implementation.</summary>
    public RamMemory(params IBlueprint[] blueprints)
        : this(new EmptyWarps(), blueprints)
    {
    }

    /// <summary>A memory of the blueprints, which answers queries through the given warps.</summary>
    public RamMemory(IWarps warps, params IBlueprint[] blueprints)
        : this(warps, new EmptyChangeStagingStores<IWritingChangeSet>(), blueprints)
    {
    }

    /// <summary>The imprinted memory of the stores in the process, answering queries through the given warps.</summary>
    private static IMemory ImprintedStoreMemory(
        IWarps warps,
        IChangeStagingStores<IWritingChangeSet> changeStagingStores,
        IBlueprint[] blueprints,
        IGuard guard,
        IQueryKinds kinds
    ) =>
        new ImprintedMemory(
            warps,
            identities => DeterminismVerifyingStoreMemory(identities, changeStagingStores, guard, kinds),
            blueprints
        );

    /// <summary>The memory of the stores in the process, its reads and commits taking turns of the given guard, the first query of each of the given kinds verified deterministic.</summary>
    private static IMemory DeterminismVerifyingStoreMemory(
        IIdentities identities,
        IChangeStagingStores<IWritingChangeSet> changeStagingStores,
        IGuard guard,
        IQueryKinds kinds
    )
    {
        var changeSet = new RamWritingChangeSet();
        var stores = new OwnAndAddedStores<IWritingChangeSet>(
            new RamStores(identities, changeSet),
            changeStagingStores,
            changeSet
        );
        var turnTakingStores = new TurnTakingStores(guard, stores);
        return new DeterminismVerifyingMemory(
            guard,
            kinds,
            new AsMemory(
                new AsRecall(
                    new AllStoredEntities(turnTakingStores)
                ),
                new StoreBranches(
                    turnTakingStores,
                    identities,
                    new TurnTakingCommit(
                        guard,
                        new WritingPublishingCommit(
                            changeSet,
                            new StoreCommit(stores)
                        )
                    )
                )
            )
        );
    }
}
