using Apia.Blobs;
using Apia.Composition;
using Apia.Identity;
using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;
using Apia.Memory.Entities;
using Apia.Query;

namespace Apia.Ram;

/// <summary>
/// A memory in process for tests, prototypes and single-process state: a use case sees the behaviour it later
/// gets on disk or in a database.
/// </summary>
/// <remarks>
/// Entities stay in memory as the instances saved, so give the use case immutable entities. Commits run one at
/// a time and a read sees the state before or after a commit. One entity type takes a specialised store at
/// composition, the seam that replaces it without touching a use case; every store writes into the
/// staged writings of the memory. A type whose blueprint names a
/// <see cref="BlobFeature"/> keeps blobs.
/// </remarks>
public sealed class RamMemory : MemoryEnvelope
{
    /// <summary>A memory of these types, whose queries all answer by their own implementation.</summary>
    public RamMemory(params IBlueprints[] types)
        : this(new EmptyWarps(), types)
    {
    }

    /// <summary>A memory of these types, which answers queries through the given warps.</summary>
    public RamMemory(IWarps warps, params IBlueprints[] types)
        : this(warps, new EmptyStores<IStagedWritings>(), types)
    {
    }

    /// <summary>A memory in which the given types keep a specialised store, made once in the writings a commit holds back until every store has taken its share.</summary>
    public RamMemory(IWarps warps, IStoresPerCommit<IStagedWritings> stores, params IBlueprints[] types)
        : this(
            warps,
            stores,
            new JoinedBlueprints(types)
        )
    {
    }

    private RamMemory(IWarps warps, IStoresPerCommit<IStagedWritings> stores, IBlueprints types)
        : base(() =>
            types.Memory(
                warps,
                Plain(
                    types.Identities(),
                    warps,
                    stores
                )
            )
        )
    {
    }

    /// <summary>The memory over Ram ahead of any feature, its stores queued behind one guard of the process.</summary>
    private static IMemory Plain(
        IIdentities identities,
        IWarps warps,
        IStoresPerCommit<IStagedWritings> stores
    )
    {
        var writings = new RamStagedWritings();
        var specialised = new SpecialisedStores<IStagedWritings>(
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
                new AllStoredEntities(inTurn),
                warps
            ),
            new StoreBranches(
                inTurn,
                identities,
                warps,
                new TurnTakingCommitStep(
                    guard,
                    new RamCommitStep(
                        writings,
                        new ReadComparingCommitStep(
                            specialised,
                            new StoreCommitStep(specialised)
                        )
                    )
                )
            )
        );
    }
}
