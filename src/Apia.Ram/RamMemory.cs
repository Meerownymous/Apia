using System.Runtime.CompilerServices;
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
using Apia.Memory.Branch.Counts;

namespace Apia.Ram;

/// <summary>A memory in the process, which keeps entities as the very instances saved.</summary>
public sealed class RamMemory(IWarps warps, IChangeStagingStores<IWritingChangeSet> changeStagingStores, params IBlueprint[] blueprints)
    : MemoryEnvelope(
        new ImprintedMemory(
            warps,
            (identities, indexes) =>
                StoreMemory(
                    identities,
                    indexes,
                    changeStagingStores,
                    new JoinedBlueprint(blueprints)
                ),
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

    /// <summary>The memory of the stores in the process, whose reads wait for a publication alone.</summary>
    private static IMemory StoreMemory(
        IIdentities identities,
        IIndexes indexes,
        IChangeStagingStores<IWritingChangeSet> changeStagingStores,
        IBlueprint blueprint
    )
    {
        var publication = new StrongBox<Task>(Task.CompletedTask);
        var changeSet = new PublicationNotingChangeSet(
            publication,
            new RamWritingChangeSet()
        );
        var ownStores = new RamStores(identities, indexes, changeSet);
        var addedStores = new RememberingChangeStagingStores<IWritingChangeSet>(changeStagingStores);
        var commitStores = new OwnAndAddedStores<IWritingChangeSet>(ownStores, addedStores, changeSet);
        var commits = new ProcessGuard(
            new SemaphoreSlim(1, 1)
        );
        var countStore = new RamStore<CommitCount>(
            new AsIdentity<CommitCount>(count => count.Id),
            changeSet
        );
        // The stores of the memory itself change in a publication alone. An added store may change at any point of a
        // commit, so its reads take the turn of the commits.
        var readStores = new IdentityVerifyingStores(
            identities,
            new OwnAndAddedStores<IWritingChangeSet>(
                new TurnTakingStores(
                    new PublicationAwaitingGuard(publication),
                    ownStores
                ),
                new TurnTakingStagingStores<IWritingChangeSet>(commits, addedStores),
                changeSet
            )
        );
        var readCounts = new StoreCommitCounts(
            new TurnTakingStore<CommitCount>(
                new PublicationAwaitingGuard(publication),
                countStore
            )
        );
        var commitCounts = new StoreCommitCounts(countStore);
        // A read writes nothing, so its counts are never raised.
        var verifyingStores = new ImprintedStores(
            blueprint,
            readStores,
            new StoreCountedReads(readStores, readCounts),
            readCounts
        );
        return new AsMemory(
            new AsRecall(
                new AllStoredEntities(verifyingStores)
            ),
            new StoreMemorizing(
                verifyingStores,
                identities,
                new TurnTakingCommit(
                    commits,
                    new WritingPublishingCommit(
                        changeSet,
                        new StoreCommit(
                            // The stores of a seldom written entity raise its count in the change set of the commit.
                            new ImprintedStores(
                                blueprint,
                                commitStores,
                                new StoreCountedReads(commitStores, commitCounts),
                                commitCounts
                            )
                        )
                    )
                )
            )
        );
    }
}
