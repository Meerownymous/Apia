using Apia.Identity;
using Apia.Indexes;
using Apia.Memory.Blobs;
using Apia.Memory.Blueprint;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Branch;
using Apia.Memory.Entities;
using Apia.Memory.Store;
using Apia.Memory;
using Apia.Query;

namespace Apia.Ram;

/// <summary>A memory in the process, keeping entities as the very instances saved.</summary>
/// <remarks>
/// Commits run one at a time, and a read sees the state before or after a commit. Entities the change staging stores
/// hold are kept there. A blueprint naming a <see cref="BlobFeature"/> keeps blobs. A <see cref="DeterminismVerifyingMemory"/>
/// around it asks every query twice and throws, naming the query, where the two answers differ: a query that differs by
/// itself sends commits stale on a backend with other writers, which Ram alone does not show.
/// </remarks>
public sealed class RamMemory(IWarps warps, IChangeStagingStores<IWritingChangeSet> changeStagingStores, params IBlueprint[] blueprints)
    : MemoryEnvelope(
        new ImprintedMemory(
            warps,
            (identities, indexes) => StoreMemory(identities, indexes, changeStagingStores),
            blueprints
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

    /// <summary>The memory of the stores in the process, its reads and commits taking turns.</summary>
    private static IMemory StoreMemory(
        IIdentities identities,
        IIndexes indexes,
        IChangeStagingStores<IWritingChangeSet> changeStagingStores
    )
    {
        var changeSet = new RamWritingChangeSet();
        var stores = new OwnAndAddedStores<IWritingChangeSet>(
            new RamStores(identities, indexes, changeSet),
            changeStagingStores,
            changeSet
        );
        var guard = new ProcessGuard(
            new SemaphoreSlim(1, 1)
        );
        var verifyingStores = new IdentityVerifyingStores(
            identities,
            new TurnTakingStores(guard, stores)
        );
        return new AsMemory(
            new AsRecall(
                new AllStoredEntities(verifyingStores)
            ),
            new StoreBranches(
                verifyingStores,
                identities,
                new TurnTakingCommit(
                    guard,
                    new WritingPublishingCommit(
                        changeSet,
                        new StoreCommit(stores)
                    )
                )
            )
        );
    }
}
