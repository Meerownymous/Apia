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

/// <summary>Memory in this process that keeps the saved objects themselves, not copies.</summary>
public sealed class RamMemory(IWarps warps, IChangeStagingStores<IWritingChangeSet> changeStagingStores, params IBlueprint[] blueprints)
    : MemoryEnvelope(
        new ImprintedMemory(
            warps,
            new RamContents(),
            (identities, indexes) =>
                MemoryInProcess(
                    identities,
                    indexes,
                    changeStagingStores,
                    new JoinedBlueprint(blueprints)
                ),
            blueprints
        )
    )
{
    /// <summary>Memory without warps.</summary>
    public RamMemory(params IBlueprint[] blueprints)
        : this(new EmptyWarps(), blueprints)
    {
    }

    public RamMemory(IWarps warps, params IBlueprint[] blueprints)
        : this(warps, new EmptyChangeStagingStores<IWritingChangeSet>(), blueprints)
    {
    }

    private static IMemory MemoryInProcess(
        IIdentities identities,
        IIndexes indexes,
        IChangeStagingStores<IWritingChangeSet> changeStagingStores,
        IBlueprint blueprint
    )
    {
        var publication = new VolatileValue<Task>(Task.CompletedTask);
        var changeSet = new PublicationNotingChangeSet(
            publication,
            new RamWritingChangeSet()
        );
        var ownStores = new RamStores(identities, indexes, changeSet);
        var addedStores = new RememberingChangeStagingStores<IWritingChangeSet>(changeStagingStores);
        var commitStores = new OwnAndAddedStores<IWritingChangeSet>(ownStores, addedStores, changeSet);
        var commits = new ProcessGuard(new SemaphoreSlim(1, 1));
        var countStore = new RamStore<CommitCount>(
            new AsIdentity<CommitCount>(count => count.Id),
            changeSet
        );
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
        var verifyingStores = new ImprintedStores(
            blueprint,
            readStores,
            readCounts
        );
        return new AsMemory(
            new AsRecall(new AllStoredEntities(verifyingStores)),
            new StoreMemorizing(
                verifyingStores,
                identities,
                new TurnTakingCommit(
                    commits,
                    new WritingPublishingCommit(
                        changeSet,
                        new StoreCommit(
                            new ImprintedStores(
                                blueprint,
                                commitStores,
                                commitCounts
                            )
                        )
                    )
                )
            )
        );
    }
}
