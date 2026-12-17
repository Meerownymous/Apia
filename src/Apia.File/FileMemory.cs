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

namespace Apia.File;

/// <summary>A memory in files under one directory, for a single process.</summary>
/// <remarks>A directory an earlier version wrote throws InvalidOperationException.</remarks>
public sealed class FileMemory(
    string directory, IWarps warps, IChangeStagingStores<IFileChangeSet> changeStagingStores, params IBlueprint[] blueprints
)
    : MemoryEnvelope(
        new ImprintedMemory(
            warps,
            (identities, indexes) =>
                StoreMemory(
                    directory,
                    identities,
                    indexes,
                    changeStagingStores,
                    new JoinedBlueprint(blueprints)
                ),
            blueprints
        )
    )
{
    private const string TURN_FILE_NAME = ".apia.turn";
    private const string VISIBLE_FILE_NAME = ".apia.visible";

    /// <summary>A memory under the directory whose queries answer by themselves.</summary>
    public FileMemory(string directory, params IBlueprint[] blueprints)
        : this(directory, new EmptyWarps(), blueprints)
    {
    }

    /// <summary>A memory under the directory that answers queries through the given warps.</summary>
    public FileMemory(string directory, IWarps warps, params IBlueprint[] blueprints)
        : this(directory, warps, new EmptyChangeStagingStores<IFileChangeSet>(), blueprints)
    {
    }

    /// <summary>The memory of the stores under the directory.</summary>
    private static IMemory StoreMemory(
        string directory,
        IIdentities identities,
        IIndexes indexes,
        IChangeStagingStores<IFileChangeSet> changeStagingStores,
        IBlueprint blueprint
    )
    {
        var commits = new DirectoryGuard(
            directory,
            TURN_FILE_NAME,
            new SemaphoreSlim(1, 1)
        );
        var log = new FileCommitLog(directory);
        var arrivals = new SemaphoreSlim(1, 1);
        var room = new SemaphoreSlim(1, 1);
        // A publication keeps the arrivals while it waits for the room, so the reads that arrive after it wait for it.
        var changeSet = new DirectoryFileChangeSet(
            directory,
            new JoinedGuard(
                new JoinedGuard(
                    new ProcessGuard(arrivals),
                    new ProcessGuard(room)
                ),
                new DirectoryGuard(
                    directory,
                    VISIBLE_FILE_NAME,
                    new SemaphoreSlim(1, 1)
                )
            ),
            log
        );
        var readers = new JoinedGuard(
            new SharedProcessGuard(arrivals, room),
            new SharedDirectoryGuard(directory, VISIBLE_FILE_NAME)
        );
        var addedStores = new RememberingChangeStagingStores<IFileChangeSet>(
            new PublicationFinishingStagingStores(changeStagingStores, readers)
        );
        var readStores = new IdentityVerifyingStores(
            identities,
            new OwnAndAddedStores<IFileChangeSet>(
                new FileStores(directory, identities, indexes, changeSet, readers),
                addedStores,
                changeSet
            )
        );
        var verifyingStores = blueprint.Imprinted(
            readStores,
            new StoreCountedReads(
                readStores,
                new StoreCommitCounts(
                    CountStore(directory, changeSet, readers)
                )
            )
        );
        return new AsMemory(
            new AsRecall(
                new AllStoredEntities(verifyingStores)
            ),
            new StoreMemorizing(
                verifyingStores,
                identities,
                // The flush takes a turn of its own behind the commits that wait, so they share one.
                new LogFlushingCommit(
                    new FlushSharingCommitLog(
                        commits,
                        new ChangeSettlingCommitLog(changeSet, log)
                    ),
                    new TurnTakingCommit(
                        commits,
                        new FilePublishingCommit(
                            changeSet,
                            // A commit holds the directory alone, and every publication runs within one. So its own
                            // stores read without the turn of the readers: the guard they get is theirs alone.
                            new StoreCommit(
                                new OwnAndAddedStores<IFileChangeSet>(
                                    new FileStores(
                                        directory,
                                        identities,
                                        indexes,
                                        changeSet,
                                        new ProcessGuard(
                                            new SemaphoreSlim(1, 1)
                                        )
                                    ),
                                    addedStores,
                                    changeSet
                                ),
                                new EntitySiftingCommitCounts(
                                    blueprint.CountedEntities(),
                                    new StoreCommitCounts(
                                        CountStore(
                                            directory,
                                            changeSet,
                                            new ProcessGuard(
                                                new SemaphoreSlim(1, 1)
                                            )
                                        )
                                    )
                                )
                            )
                        )
                    )
                )
            )
        );
    }

    /// <summary>The store of the commit counts under the directory.</summary>
    private static IStore<CommitCount> CountStore(string directory, IFileChangeSet changeSet, IGuard guard) =>
        new FileStore<CommitCount>(
            new AsIdentity<CommitCount>(count => count.Id),
            changeSet,
            guard,
            new IndexedEntityFiles<CommitCount>(directory, new SystemTextEntityJson<CommitCount>())
        );
}
