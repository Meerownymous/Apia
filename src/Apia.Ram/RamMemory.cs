using Apia.Memory.Blobs;
using Apia.Composition;
using Apia.Identity;
using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;
using Apia.Memory.Entities;
using Apia.Query;

namespace Apia.Ram;

/// <summary>A memory in the process, keeping entities as the very instances saved.</summary>
/// <remarks>
/// Commits run one at a time, and a read sees the state before or after a commit. A type the given stores hold is
/// kept in theirs. A type whose blueprint names a <see cref="BlobFeature"/> keeps blobs.
/// </remarks>
public sealed class RamMemory(IWarps warps, ITargetedStores<IStagedWritings> stores, params IBlueprints[] types)
    : MemoryEnvelope(
        new BlueprintMemory(
            warps,
            identities => Plain(identities, stores),
            types
        )
    )
{
    /// <summary>A memory of these types, whose queries all answer by their own implementation.</summary>
    public RamMemory(params IBlueprints[] types)
        : this(new EmptyWarps(), types)
    {
    }

    /// <summary>A memory of these types, which answers queries through the given warps.</summary>
    public RamMemory(IWarps warps, params IBlueprints[] types)
        : this(warps, new EmptyTargetedStores<IStagedWritings>(), types)
    {
    }

    /// <summary>The memory without features and warps, its reads and commits taking turns.</summary>
    private static IMemory Plain(
        IIdentities identities,
        ITargetedStores<IStagedWritings> stores
    )
    {
        var writings = new RamStagedWritings();
        var specialised = new OwnAndSpecialisedStores<IStagedWritings>(
            new RamStores(identities, writings),
            stores,
            writings
        );
        var guard = new ProcessGuard(
            new SemaphoreSlim(1, 1)
        );
        var inTurn = new TurnTakingStores(guard, specialised);
        return new AsMemory(
            new AsRecall(
                new AllStoredEntities(inTurn)
            ),
            new StoreBranches(
                inTurn,
                identities,
                new AnswerConfirmingCommit(
                    inTurn,
                    new TurnTakingCommit(
                        guard,
                        new WritingPublishingCommit(
                            writings,
                            new TypeVersioningCommit(specialised)
                        )
                    )
                )
            )
        );
    }
}
