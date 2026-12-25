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

/// <summary>A memory in files under one directory.</summary>
/// <remarks>A directory that an earlier version wrote throws InvalidOperationException.</remarks>
// Several memories and processes may use the directory at the same time, for they take turns.
public sealed class FileMemory(
    string directory, IWarps warps, IChangeStagingStores<IFileChangeSet> changeStagingStores, params IBlueprint[] blueprints
)
    : MemoryEnvelope(
        new ImprintedMemory(
            warps,
            new FileContents(
                Path.Combine(directory, CONTENTS_DIRECTORY_NAME)
            ),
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
    private const string CONTENTS_DIRECTORY_NAME = "contents";

    /// <summary>A memory in the directory, without warps.</summary>
    public FileMemory(string directory, params IBlueprint[] blueprints)
        : this(directory, new EmptyWarps(), blueprints)
    {
    }

    /// <summary>A memory in the directory that answers queries through the given warps.</summary>
    public FileMemory(string directory, IWarps warps, params IBlueprint[] blueprints)
        : this(directory, warps, new EmptyChangeStagingStores<IFileChangeSet>(), blueprints)
    {
    }

    /// <summary>The memory made of the stores in the directory.</summary>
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
        // A publication keeps the arrivals while it waits for the room. So reads that arrive after it wait until it is
        // done.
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
        // A commit has the directory for itself, and every publication runs inside a commit. So the stores of a commit
        // need no turn of the readers and get a guard of their own.
        var commitStores = new OwnAndAddedStores<IFileChangeSet>(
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
        );
        var readCounts = new StoreCommitCounts(
            CountStore(directory, changeSet, readers)
        );
        var commitCounts = new StoreCommitCounts(
            CountStore(
                directory,
                changeSet,
                new ProcessGuard(
                    new SemaphoreSlim(1, 1)
                )
            )
        );
        // A read writes nothing, so its counts are never raised.
        var verifyingStores = new ImprintedStores(
            blueprint,
            readStores,
            readCounts
        );
        return new AsMemory(
            new AsRecall(
                new AllStoredEntities(verifyingStores)
            ),
            new StoreMemorizing(
                verifyingStores,
                identities,
                // The flush waits for its turn behind the commits that already wait, so they can share one flush.
                new LogFlushingCommit(
                    new FlushSharingCommitLog(
                        commits,
                        new ChangeSettlingCommitLog(changeSet, log)
                    ),
                    new TurnTakingCommit(
                        commits,
                        new FilePublishingCommit(
                            changeSet,
                            new StoreCommit(
                                // The store of a seldom written entity raises its count in the same change set as the
                                // commit.
                                new ImprintedStores(
                                    blueprint,
                                    commitStores,
                                    commitCounts
                                )
                            )
                        )
                    )
                )
            )
        );
    }

    /// <summary>The store of the commit counts in the directory.</summary>
    private static IStore<CommitCount> CountStore(string directory, IFileChangeSet changeSet, IGuard guard) =>
        new FileStore<CommitCount>(
            new AsIdentity<CommitCount>(count => count.Id),
            changeSet,
            guard,
            new IndexedEntityFiles<CommitCount>(directory, new SystemTextEntityJson<CommitCount>())
        );
}
