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

/// <summary>A memory in the process, keeping entities as the very instances saved, and checking that every query is deterministic.</summary>
/// <remarks>
/// Every query that no warp answers is asked twice, and a query whose answers differ throws an InvalidOperationException
/// naming it: a query is deterministic, and asked of the same entities it answers the same. A query that a warp answers
/// is asked of the warp once. Commits run one at a time, and a read sees the state before or after a commit; the two
/// asks of a query see the same state.
/// Entities the change staging stores hold are kept there. A blueprint naming a <see cref="BlobFeature"/> keeps blobs.
/// </remarks>
public sealed class RamMemory(IWarps warps, IChangeStagingStores<IWritingChangeSet> changeStagingStores, params IBlueprint[] blueprints)
    : MemoryEnvelope(() =>
        DeterminismVerifiedMemory(
            warps,
            changeStagingStores,
            blueprints,
            new TurnReusingGuard(
                new ProcessGuard(
                    new SemaphoreSlim(1, 1)
                )
            )
        )
    )
{
    /// <summary>A memory of the blueprint, whose queries all answer by their own implementation.</summary>
    public RamMemory(params IBlueprint[] blueprints)
        : this(new EmptyWarps(), blueprints)
    {
    }

    /// <summary>A memory of the blueprint, which answers queries through the given warps.</summary>
    public RamMemory(IWarps warps, params IBlueprint[] blueprints)
        : this(warps, new EmptyChangeStagingStores<IWritingChangeSet>(), blueprints)
    {
    }

    /// <summary>The imprinted memory of the stores in the process, answering queries through the given warps, whose own answers are verified deterministic.</summary>
    private static IMemory DeterminismVerifiedMemory(
        IWarps warps,
        IChangeStagingStores<IWritingChangeSet> changeStagingStores,
        IBlueprint[] blueprints,
        IGuard guard
    ) =>
        new ImprintedMemory(
            warps,
            identities => StoreMemory(identities, changeStagingStores, guard),
            blueprints
        );

    /// <summary>The memory of the stores in the process, its reads and commits taking turns of the given guard, its queries verified deterministic.</summary>
    private static IMemory StoreMemory(
        IIdentities identities,
        IChangeStagingStores<IWritingChangeSet> changeStagingStores,
        IGuard guard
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
