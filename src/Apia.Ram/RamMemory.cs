using Apia.Identity;
using Apia.Memory.Blobs;
using Apia.Memory.Blueprints;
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
public sealed class RamMemory(IWarps warps, ITargetedStores<IStagedWritings> stores, params IBlueprint[] blueprints)
    : MemoryEnvelope(
        new BlueprintMemory(
            warps,
            identities => PlainMemory(identities, stores),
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
        : this(warps, new EmptyTargetedStores<IStagedWritings>(), blueprints)
    {
    }

    /// <summary>The memory without features and warps, its reads and commits taking turns.</summary>
    private static IMemory PlainMemory(
        IIdentities identities,
        ITargetedStores<IStagedWritings> stores
    )
    {
        var writings = new RamStagedWritings();
        var specialisedStores = new OwnAndSpecialisedStores<IStagedWritings>(
            new RamStores(identities, writings),
            stores,
            writings
        );
        var guard = new ProcessGuard(
            new SemaphoreSlim(1, 1)
        );
        var turnTakingStores = new TurnTakingStores(guard, specialisedStores);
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
                        writings,
                        new StoreCommit(specialisedStores)
                    )
                )
            )
        );
    }
}
