using Apia.Blobs;
using Apia.Composition;
using Apia.Identity;
using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;
using Apia.Memory.Vault;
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
/// staged writings of the memory. Name the blob types it keeps through a constructor
/// that takes <see cref="IBlobs"/>.
/// </remarks>
public sealed class RamMemory : MemoryEnvelope
{
    // Commits take turns, so one record for each type serves them all.
    private const int Spread = 1;

    /// <summary>A memory of the identified types, whose queries all answer by their own implementation, keeping no blobs.</summary>
    public RamMemory(params IIdentities[] identities)
        : this(
            new JoinedIdentities(identities),
            new EmptyWarps()
        )
    {
    }

    /// <summary>A memory in which every entity type keeps the in-process store Ram gives it, keeping no blobs.</summary>
    public RamMemory(IIdentities identities, IWarps warps)
        : this(identities, warps, new EmptyBlobs(), new EmptyStores<IStagedWritings>())
    {
    }

    /// <summary>A memory in which the given types keep a specialised store, made once in the writings a commit holds back until every store has taken its share.</summary>
    public RamMemory(IIdentities identities, IWarps warps, IStoresPerCommit<IStagedWritings> stores)
        : this(identities, warps, new EmptyBlobs(), stores)
    {
    }

    /// <summary>A memory in which every entity type keeps the in-process store Ram gives it, keeping blobs of the given blob types.</summary>
    public RamMemory(IIdentities identities, IWarps warps, IBlobs blobs)
        : this(identities, warps, blobs, new EmptyStores<IStagedWritings>())
    {
    }

    /// <summary>A memory keeping blobs of the given blob types, in which the given types keep a specialised store made once, staging into the memory's staged writings.</summary>
    public RamMemory(IIdentities identities, IWarps warps, IBlobs blobs, IStoresPerCommit<IStagedWritings> stores)
        : this(identities, warps, blobs, new RamContents(), stores)
    {
    }

    /// <summary>
    /// A memory keeping blobs of the given blob types with their raw data in the given contents, an object store as
    /// well, in which the given types keep a specialised store made once, staging into the memory's staged writings.
    /// </summary>
    public RamMemory(
        IIdentities identities,
        IWarps warps,
        IBlobs blobs,
        IContents contents,
        IStoresPerCommit<IStagedWritings> stores
    )
        : base(() =>
            Composed(
                identities,
                warps,
                blobs,
                contents,
                stores
            )
        )
    {
    }

    /// <summary>The memory over Ram, its stores queued behind one guard of the process.</summary>
    private static IMemory Composed(
        IIdentities identities,
        IWarps warps,
        IBlobs blobs,
        IContents contents,
        IStoresPerCommit<IStagedWritings> stores
    )
    {
        var identified = new BlobIdentities(blobs, identities);
        var writings = new RamStagedWritings();
        var specialised = new SpecialisedStores<IStagedWritings>(
            new RamStores(identified, writings),
            stores,
            writings
        );
        var guard = new ProcessGuard(
            new SemaphoreSlim(1, 1)
        );
        var queued = new QueuedStores(guard, specialised);
        return new AsMemory(
            new AsRecall(
                new BlobVaults(
                    blobs,
                    contents,
                    new StoreVaults(queued)
                ),
                warps
            ),
            new StoreBranches(
                queued,
                identified,
                warps,
                blobs,
                contents,
                new QueuedCommitStep(
                    guard,
                    new RamCommitStep(
                        writings,
                        new QuestionVerifyingCommitStep(
                            specialised,
                            Spread,
                            new ComparedCommitStep(
                                specialised,
                                new TypeRecordingCommitStep(
                                    specialised,
                                    Spread,
                                    new StoreCommitStep(specialised)
                                )
                            )
                        )
                    )
                )
            )
        );
    }
}
