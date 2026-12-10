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

/// <summary>A memory in the process, keeping entities as the very instances saved.</summary>
/// <remarks>
/// Commits run one at a time, and a read sees the state before or after a commit. Entities a given store holds are
/// kept in it. A blueprint naming a <see cref="BlobFeature"/> keeps blobs.
/// </remarks>
public sealed class RamMemory(IWarps warps, IChangeSetStores<IWritingChangeSet> changeSetStores, params IBlueprint[] blueprints)
    : MemoryEnvelope(
        new BlueprintMemory(
            warps,
            identities => PlainMemory(identities, changeSetStores),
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
        : this(warps, new EmptyChangeSetStores<IWritingChangeSet>(), blueprints)
    {
    }

    /// <summary>The memory without features and warps, its reads and commits taking turns.</summary>
    private static IMemory PlainMemory(
        IIdentities identities,
        IChangeSetStores<IWritingChangeSet> changeSetStores
    )
    {
        var changeSet = new RamWritingChangeSet();
        var stores = new OwnAndChangeSetStores<IWritingChangeSet>(
            new RamStores(identities, changeSet),
            changeSetStores,
            changeSet
        );
        var guard = new ProcessGuard(
            new SemaphoreSlim(1, 1)
        );
        var turnTakingStores = new TurnTakingStores(guard, stores);
        return new AsMemory(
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
        );
    }
}
